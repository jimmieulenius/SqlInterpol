using System.Data;
using FirebirdSql.Data.FirebirdClient;
using FirebirdSql.Data.Isql;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for Firebird, handling database auto-creation,
/// schema resets, and multi-statement script execution via <see cref="FbBatchExecution"/>.
/// </summary>
public class FirebirdFixture : SqlFixtureBase
{
    private const int LockConflictErrorCode = 335544345;
    private const int UnsuccessfulMetadataUpdateErrorCode = 335544351;
    private const int MaxDropRetries = 5;

    private static readonly FbTransactionOptions ResetTransactionOptions = new()
    {
        TransactionBehavior =
            FbTransactionBehavior.Write |
            FbTransactionBehavior.ReadCommitted |
            FbTransactionBehavior.RecVersion |
            FbTransactionBehavior.Wait,
        WaitTimeout = TimeSpan.FromSeconds(5)
    };

    protected override SqlDialectKind Dialect => SqlDialectKind.Firebird;

    protected override string DefaultConnectionString =>
        $"User=sysdba;Password={SqlFixtureConfig.GetEnv("E2E_FIREBIRD_PASSWORD") ?? "masterkey"};Database=/firebird/data/test.fdb;DataSource=localhost;Port=3050;Dialect=3;Pooling=false;";

    protected override (string Host, int Port)? ResolveTcpEndpoint(string connectionString)
    {
        var csb = new FbConnectionStringBuilder(connectionString);
        if (csb.ServerType != FbServerType.Default || string.IsNullOrWhiteSpace(csb.DataSource))
            return null;

        return (csb.DataSource.Trim(), csb.Port > 0 ? csb.Port : 3050);
    }

    protected override IDbConnection CreateConnection()
    {
        var cs = ConnectionString;
        try
        {
            using var probe = new FbConnection(cs);
            probe.Open();
            probe.Close();
            FbConnection.ClearPool(probe);
        }
        catch (FbException ex) when (ex.ErrorCode == 335544344)
        {
            FbConnection.CreateDatabase(cs, pageSize: 16384, forcedWrites: false, overwrite: false);
        }

        return new FbConnection(cs);
    }

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.Firebird(options);

    /// <summary>
    /// Detaches and reattaches the Firebird session to clear any attachment-level statement/metadata
    /// references, then drops all user procedures, foreign keys, views, tables, and generators using
    /// explicit <c>WAIT</c> transactions.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not FbConnection fbConnection)
            return;

        // Reconnect the same FbConnection instance (preserving SqlTestCase.CurrentConnection.Value)
        // so Firebird releases all server-side statement handles and attachment metadata caches.
        ReconnectCleanly(fbConnection);

        var dropStatements = CollectDropStatements(fbConnection);
        foreach (var stmt in dropStatements)
        {
            ExecuteDdlWithRetry(fbConnection, stmt);
        }
    }

    protected override void ExecuteSql(string sql)
    {
        if (Connection is not FbConnection fbConnection || string.IsNullOrWhiteSpace(sql))
            return;

        var script = new FbScript(sql);
        script.Parse();

        var batch = new FbBatchExecution(fbConnection);
        batch.AppendSqlStatements(script);
        batch.Execute();
    }

    private static void ReconnectCleanly(FbConnection fbConnection)
    {
        if (fbConnection.State != ConnectionState.Closed)
        {
            fbConnection.Close();
        }

        FbConnection.ClearPool(fbConnection);
        fbConnection.Open();
    }

    private static List<string> CollectDropStatements(FbConnection fbConnection)
    {
        const string metadataQuery = """
            SELECT 0 AS sort_order, 'DROP PROCEDURE "' || TRIM(p.RDB$PROCEDURE_NAME) || '"' AS ddl
            FROM RDB$PROCEDURES p
            WHERE COALESCE(p.RDB$SYSTEM_FLAG, 0) = 0

            UNION ALL

            SELECT 1 AS sort_order, 'ALTER TABLE "' || TRIM(rc.RDB$RELATION_NAME) || '" DROP CONSTRAINT "' || TRIM(rc.RDB$CONSTRAINT_NAME) || '"' AS ddl
            FROM RDB$RELATION_CONSTRAINTS rc
            WHERE rc.RDB$CONSTRAINT_TYPE = 'FOREIGN KEY'

            UNION ALL

            SELECT 2 AS sort_order, 'DROP VIEW "' || TRIM(r.RDB$RELATION_NAME) || '"' AS ddl
            FROM RDB$RELATIONS r
            WHERE COALESCE(r.RDB$SYSTEM_FLAG, 0) = 0 AND r.RDB$VIEW_BLR IS NOT NULL

            UNION ALL

            SELECT 3 AS sort_order, 'DROP TABLE "' || TRIM(r.RDB$RELATION_NAME) || '"' AS ddl
            FROM RDB$RELATIONS r
            WHERE COALESCE(r.RDB$SYSTEM_FLAG, 0) = 0 AND r.RDB$VIEW_BLR IS NULL

            UNION ALL

            SELECT 4 AS sort_order, 'DROP GENERATOR "' || TRIM(g.RDB$GENERATOR_NAME) || '"' AS ddl
            FROM RDB$GENERATORS g
            WHERE COALESCE(g.RDB$SYSTEM_FLAG, 0) = 0

            ORDER BY 1
            """;

        var statements = new List<string>();
        using var tx = fbConnection.BeginTransaction(ResetTransactionOptions);
        using (var cmd = new FbCommand(metadataQuery, fbConnection, tx))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                var ddl = reader.GetString(1);
                if (!string.IsNullOrWhiteSpace(ddl))
                {
                    statements.Add(ddl);
                }
            }
        }

        tx.Commit();
        return statements;
    }

    private static void ExecuteDdlWithRetry(FbConnection fbConnection, string ddl)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                using var tx = fbConnection.BeginTransaction(ResetTransactionOptions);
                using (var cmd = new FbCommand(ddl, fbConnection, tx))
                {
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return;
            }
            catch (FbException ex) when (attempt < MaxDropRetries && IsTransientObjectInUse(ex))
            {
                Thread.Sleep(100 * attempt);
                ReconnectCleanly(fbConnection);
            }
        }
    }

    private static bool IsTransientObjectInUse(FbException ex) =>
        ex.ErrorCode is LockConflictErrorCode or UnsuccessfulMetadataUpdateErrorCode ||
        ex.Message.Contains("is in use", StringComparison.OrdinalIgnoreCase) ||
        ex.Message.Contains("lock conflict", StringComparison.OrdinalIgnoreCase);
}

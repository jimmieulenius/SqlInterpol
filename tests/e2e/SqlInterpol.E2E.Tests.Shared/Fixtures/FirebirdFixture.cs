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
    protected override SqlDialectKind Dialect => SqlDialectKind.Firebird;

    protected override IDbConnection CreateConnection()
    {
        var cs = SqlFixtureConfig.GetConnectionString(SqlDialectKind.Firebird);
        try
        {
            using var probe = new FbConnection(cs);
            probe.Open();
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
    /// Drops all user-defined foreign keys, views, tables, and generators in the Firebird test database.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not FbConnection fbConnection)
            return;

        using var cmd = fbConnection.CreateCommand();
        cmd.CommandText = """
            EXECUTE BLOCK AS
            DECLARE VARIABLE stmt VARCHAR(1024);
            BEGIN
                -- 1. Drop foreign key constraints first
                FOR SELECT 'ALTER TABLE "' || TRIM(rc.RDB$RELATION_NAME) || '" DROP CONSTRAINT "' || TRIM(rc.RDB$CONSTRAINT_NAME) || '"'
                    FROM RDB$RELATION_CONSTRAINTS rc
                    WHERE rc.RDB$CONSTRAINT_TYPE = 'FOREIGN KEY'
                    INTO :stmt
                DO EXECUTE STATEMENT :stmt;

                -- 2. Drop user views
                FOR SELECT 'DROP VIEW "' || TRIM(r.RDB$RELATION_NAME) || '"'
                    FROM RDB$RELATIONS r
                    WHERE COALESCE(r.RDB$SYSTEM_FLAG, 0) = 0 AND r.RDB$VIEW_BLR IS NOT NULL
                    INTO :stmt
                DO EXECUTE STATEMENT :stmt;

                -- 3. Drop user tables
                FOR SELECT 'DROP TABLE "' || TRIM(r.RDB$RELATION_NAME) || '"'
                    FROM RDB$RELATIONS r
                    WHERE COALESCE(r.RDB$SYSTEM_FLAG, 0) = 0 AND r.RDB$VIEW_BLR IS NULL
                    INTO :stmt
                DO EXECUTE STATEMENT :stmt;

                -- 4. Drop user generators/sequences
                FOR SELECT 'DROP GENERATOR "' || TRIM(g.RDB$GENERATOR_NAME) || '"'
                    FROM RDB$GENERATORS g
                    WHERE COALESCE(g.RDB$SYSTEM_FLAG, 0) = 0
                    INTO :stmt
                DO EXECUTE STATEMENT :stmt;
            END
            """;

        cmd.ExecuteNonQuery();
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
}
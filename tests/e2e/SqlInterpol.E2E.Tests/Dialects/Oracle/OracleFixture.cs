using System.Data;
using Oracle.ManagedDataAccess.Client;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Framework;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[CollectionDefinition("Oracle E2E", DisableParallelization = true)]
public sealed class OracleCollection : ICollectionFixture<OracleFixture>
{
}

public class OracleFixture : E2EDatabaseTestSuiteBase
{
    private static readonly HashSet<string> ProtectedUsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "SYS", "SYSTEM", "OUTLN", "DIP", "XS$NULL", "DBSFWUSER", "ORACLE_OCM",
        "DBSNMP", "APPQOSSYS", "GGSYS", "ANONYMOUS", "CTXSYS", "DVSYS", "DVF",
        "GSMADMIN_INTERNAL", "MDSYS", "OLAPSYS", "XDB", "WMSYS", "GSMCATUSER",
        "MDDATA", "SYSBACKUP", "REMOTE_SCHEDULER_AGENT", "GSMUSER", "SYSRAC",
        "OJVMSYS", "AUDSYS", "ORDSYS", "ORDDATA", "ORDPLUGINS", "SI_INFORMTN_SCHEMA",
        "LBACSYS", "SYSKM", "DGPDB_INT", "VECSYS", "PDBADMIN", "SQLINTERPOL_USER"
    };

    protected override SqlDialectKind Dialect => SqlDialectKind.Oracle;

    protected override TimeSpan ConnectionTimeout => TimeSpan.FromSeconds(90);

    protected override IDbConnection CreateConnection()
    {
        EnsureAppUserPrivileges();
        return new OracleConnection(E2EConfig.GetConnectionString(SqlDialectKind.Oracle));
    }

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.Oracle(options);

    private static void EnsureAppUserPrivileges()
    {
        var sysCs = $"Data Source=localhost:1521/FREEPDB1;User Id=sys;Password={E2EConfig.DbPassword};DBA Privilege=SYSDBA;";
        using var sysConn = new OracleConnection(sysCs);
        sysConn.Open();

        using var cmd = sysConn.CreateCommand();
        cmd.CommandText = "GRANT CREATE USER, ALTER USER, DROP USER, CREATE ANY TABLE, DROP ANY TABLE, UNLIMITED TABLESPACE TO SQLINTERPOL_USER";
        cmd.ExecuteNonQuery();
    }

    public override async Task ResetDatabaseAsync()
    {
        if (Connection is not OracleConnection oracleConnection)
            return;

        // 1. Drop any test-created schemas (Oracle users)
        var extraSchemas = new List<string>();
        await using (var userCmd = oracleConnection.CreateCommand())
        {
            userCmd.CommandText = "SELECT USERNAME FROM ALL_USERS WHERE ORACLE_MAINTAINED = 'N'";
            await using var reader = await userCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var username = reader.GetString(0);
                if (!ProtectedUsers.Contains(username))
                {
                    extraSchemas.Add(username);
                }
            }
        }

        foreach (var schema in extraSchemas)
        {
            await using var dropUserCmd = oracleConnection.CreateCommand();
            dropUserCmd.CommandText = $"DROP USER \"{schema.Replace("\"", "\"\"")}\" CASCADE";
            await dropUserCmd.ExecuteNonQueryAsync();
        }

        // 2. Drop all user tables, views, and sequences in SQLINTERPOL_USER
        await using var cleanupCmd = oracleConnection.CreateCommand();
        cleanupCmd.CommandText = """
            BEGIN
                FOR t IN (SELECT table_name FROM user_tables) LOOP
                    EXECUTE IMMEDIATE 'DROP TABLE "' || t.table_name || '" CASCADE CONSTRAINTS PURGE';
                END LOOP;
                FOR v IN (SELECT view_name FROM user_views) LOOP
                    EXECUTE IMMEDIATE 'DROP VIEW "' || v.view_name || '"';
                END LOOP;
                FOR s IN (SELECT sequence_name FROM user_sequences) LOOP
                    EXECUTE IMMEDIATE 'DROP SEQUENCE "' || s.sequence_name || '"';
                END LOOP;
            END;
            """;

        await cleanupCmd.ExecuteNonQueryAsync();
    }

    protected override void ExecuteSql(string sql)
    {
        if (Connection is not OracleConnection oracleConnection || string.IsNullOrWhiteSpace(sql))
            return;

        var trimmed = sql.Trim();

        // Execute anonymous PL/SQL blocks intact
        if (trimmed.StartsWith("BEGIN", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("DECLARE", StringComparison.OrdinalIgnoreCase))
        {
            using var plsqlCmd = oracleConnection.CreateCommand();
            plsqlCmd.CommandText = trimmed.TrimEnd('/');
            plsqlCmd.ExecuteNonQuery();
            return;
        }

        // Split individual SQL DDL/DML statements terminated by ';'
        var statements = trimmed
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s));

        foreach (var statement in statements)
        {
            using var cmd = oracleConnection.CreateCommand();
            cmd.CommandText = statement;
            cmd.ExecuteNonQuery();
        }
    }
}
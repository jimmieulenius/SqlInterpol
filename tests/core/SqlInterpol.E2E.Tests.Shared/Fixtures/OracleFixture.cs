using System.Data;
using System.Globalization;
using Oracle.ManagedDataAccess.Client;
using SqlInterpol.AdoNet;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for Oracle, handling connection setup, ephemeral container privilege grants,
/// schema and object resets, and multi-statement/PL/SQL script execution.
/// </summary>
public class OracleFixture : SqlFixtureBase
{
    static OracleFixture()
    {
        // ODP.NET defaults CommandTimeout to 0 (infinite); bound all E2E commands to 60s.
        OracleConfiguration.CommandTimeout = 60;

        SqlInterpolAdoNetExtensions.BinderStrategyResolvers.Add(
            static commandType => typeof(OracleCommand).IsAssignableFrom(commandType)
                ? OracleParameterBinderStrategy.Instance
                : null);
    }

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

    protected override string DefaultConnectionString =>
        $"Data Source=localhost:1521/FREEPDB1;User Id=sqlinterpol_user;Password={SqlFixtureConfig.DbPassword};Pooling=false;Statement Cache Size=0;";

    protected override (string Host, int Port)? ResolveTcpEndpoint(string connectionString)
    {
        var csb = new OracleConnectionStringBuilder(connectionString);
        var ds = csb.DataSource?.Trim();
        if (string.IsNullOrEmpty(ds) || ds.StartsWith('('))
            return null;

        if (ds.StartsWith("//", StringComparison.Ordinal))
            ds = ds[2..];

        bool hasServiceSlash = false;
        int slashIdx = ds.IndexOf('/');
        if (slashIdx >= 0)
        {
            hasServiceSlash = true;
            ds = ds[..slashIdx];
        }

        int colonIdx = ds.LastIndexOf(':');
        if (colonIdx > 0)
        {
            var host = ds[..colonIdx].Trim();
            return int.TryParse(ds[(colonIdx + 1)..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int port)
                && port > 0 && !string.IsNullOrEmpty(host)
                ? (host, port)
                : null;
        }

        return hasServiceSlash && !string.IsNullOrEmpty(ds) ? (ds.Trim(), 1521) : null;
    }

    protected override IDbConnection CreateConnection() =>
        new OracleConnection(ConnectionString) { KeepAlive = true };

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.Oracle(options);

    /// <summary>
    /// Opens the Oracle E2E connection, ensures <c>DBA</c> privileges are granted once per container,
    /// and configures bounded DDL lock wait semantics on the session.
    /// </summary>
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync().ConfigureAwait(false);

        if (Connection is OracleConnection oracleConnection)
        {
            await EnsureAppUserPrivilegesAsync(oracleConnection, ConnectionString).ConfigureAwait(false);
        }
    }

    private static async Task EnsureAppUserPrivilegesAsync(OracleConnection appConnection, string connectionString)
    {
        bool hasActiveDbaRole;
        await using (var checkActiveCmd = appConnection.CreateCommand())
        {
            checkActiveCmd.CommandText = "SELECT COUNT(*) FROM SESSION_ROLES WHERE ROLE = 'DBA'";
            hasActiveDbaRole = Convert.ToInt32(
                await checkActiveCmd.ExecuteScalarAsync().ConfigureAwait(false),
                CultureInfo.InvariantCulture) > 0;
        }

        if (!hasActiveDbaRole)
        {
            bool hasGrantedDbaRole;
            await using (var checkGrantedCmd = appConnection.CreateCommand())
            {
                checkGrantedCmd.CommandText = "SELECT COUNT(*) FROM USER_ROLE_PRIVS WHERE GRANTED_ROLE = 'DBA'";
                hasGrantedDbaRole = Convert.ToInt32(
                    await checkGrantedCmd.ExecuteScalarAsync().ConfigureAwait(false),
                    CultureInfo.InvariantCulture) > 0;
            }

            if (!hasGrantedDbaRole)
            {
                var appCsb = new OracleConnectionStringBuilder(connectionString);
                var dataSource = string.IsNullOrWhiteSpace(appCsb.DataSource)
                    ? "localhost:1521/FREEPDB1"
                    : appCsb.DataSource;

                var sysCsb = new OracleConnectionStringBuilder
                {
                    DataSource = dataSource,
                    UserID = "sys",
                    Password = SqlFixtureConfig.DbPassword,
                    DBAPrivilege = "SYSDBA",
                    Pooling = false
                };

                var rawUser = string.IsNullOrWhiteSpace(appCsb.UserID)
                    ? "SQLINTERPOL_USER"
                    : appCsb.UserID.Trim();
                var grantTarget = rawUser.StartsWith('"') && rawUser.EndsWith('"') && rawUser.Length >= 2
                    ? rawUser
                    : $"\"{rawUser.ToUpperInvariant().Replace("\"", "\"\"")}\"";

                await using var sysConn = new OracleConnection(sysCsb.ConnectionString) { KeepAlive = true };
                await sysConn.OpenAsync().ConfigureAwait(false);

                await using var grantCmd = sysConn.CreateCommand();
                grantCmd.CommandText = $"GRANT DBA TO {grantTarget}";
                await grantCmd.ExecuteNonQueryAsync().ConfigureAwait(false);
                await sysConn.CloseAsync().ConfigureAwait(false);
            }

            await using var roleCmd = appConnection.CreateCommand();
            roleCmd.CommandText = "SET ROLE ALL";
            await roleCmd.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        await using var ddlTimeoutCmd = appConnection.CreateCommand();
        ddlTimeoutCmd.CommandText = "ALTER SESSION SET DDL_LOCK_TIMEOUT = 15";
        await ddlTimeoutCmd.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private const int MaxOpenCursorsErrorNumber = 1000;
    private const int SessionRecycleInterval = 25;
    private int _resetCount;

    /// <summary>
    /// Drops any test-created Oracle users (schemas) and purges all procedures, tables, views,
    /// and sequences owned by the primary test user.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not OracleConnection oracleConnection)
            return;

        oracleConnection.PurgeStatementCache();

        if (++_resetCount % SessionRecycleInterval == 0)
        {
            ReconnectCleanly(oracleConnection);
        }

        try
        {
            ResetDatabaseCore(oracleConnection);
        }
        catch (OracleException ex) when (ex.Number == MaxOpenCursorsErrorNumber)
        {
            ReconnectCleanly(oracleConnection);
            ResetDatabaseCore(oracleConnection);
        }
    }

    private static void ReconnectCleanly(OracleConnection oracleConnection)
    {
        oracleConnection.PurgeStatementCache();
        bool isPooled = new OracleConnectionStringBuilder(oracleConnection.ConnectionString).Pooling;
        if (oracleConnection.State != ConnectionState.Closed)
        {
            oracleConnection.Close();
        }

        if (isPooled)
        {
            OracleConnection.ClearPool(oracleConnection);
        }

        oracleConnection.Open();
    }

    private static void ResetDatabaseCore(OracleConnection oracleConnection)
    {
        // 1. Drop any test-created schemas (Oracle users)
        var extraSchemas = new List<string>();
        using (var userCmd = oracleConnection.CreateCommand())
        {
            userCmd.CommandText = "SELECT USERNAME FROM ALL_USERS WHERE ORACLE_MAINTAINED = 'N'";
            using var reader = userCmd.ExecuteReader();
            while (reader.Read())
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
            using var dropUserCmd = oracleConnection.CreateCommand();
            dropUserCmd.CommandText = $"DROP USER \"{schema.Replace("\"", "\"\"")}\" CASCADE";
            dropUserCmd.ExecuteNonQuery();
        }

        // 2. Drop all user procedures, tables, views, and sequences in SQLINTERPOL_USER
        using var cleanupCmd = oracleConnection.CreateCommand();
        cleanupCmd.CommandText = """
            BEGIN
                FOR p IN (SELECT object_name FROM user_procedures WHERE object_type = 'PROCEDURE') LOOP
                    EXECUTE IMMEDIATE 'DROP PROCEDURE "' || p.object_name || '"';
                END LOOP;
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

        cleanupCmd.ExecuteNonQuery();
    }

    protected override void ExecuteSql(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return;

        var firstToken = GetFirstSqlToken(sql);
        if (firstToken.Equals("BEGIN", StringComparison.OrdinalIgnoreCase) ||
            firstToken.Equals("DECLARE", StringComparison.OrdinalIgnoreCase) ||
            System.Text.RegularExpressions.Regex.IsMatch(
                sql,
                @"^\s*(?:--[^\r\n]*\r?\n|/\*[\s\S]*?\*/|\s)*CREATE\s+(?:OR\s+REPLACE\s+)?(?:PROCEDURE|FUNCTION|TRIGGER|PACKAGE)\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            var block = sql.Trim();
            if (block.EndsWith('/'))
                block = block[..^1].TrimEnd();

            ExecuteSingleStatement(block);
            return;
        }

        foreach (var statement in SplitStatements(sql))
        {
            ExecuteSingleStatement(statement);
        }
    }

    private void ExecuteSingleStatement(string statement)
    {
        if (Connection is not { } connection)
            throw new InvalidOperationException("Oracle database connection is not initialized.");

        using var cmd = connection.CreateCommand();
        cmd.CommandText = statement;
        cmd.ExecuteNonQuery();
    }

    private static ReadOnlySpan<char> GetFirstSqlToken(ReadOnlySpan<char> sql)
    {
        int i = 0;
        while (i < sql.Length)
        {
            if (char.IsWhiteSpace(sql[i]))
            {
                i++;
                continue;
            }

            if (sql[i] == '-' && i + 1 < sql.Length && sql[i + 1] == '-')
            {
                i += 2;
                while (i < sql.Length && sql[i] != '\n') i++;
                continue;
            }

            if (sql[i] == '/' && i + 1 < sql.Length && sql[i + 1] == '*')
            {
                i += 2;
                while (i + 1 < sql.Length && !(sql[i] == '*' && sql[i + 1] == '/')) i++;
                i = Math.Min(i + 2, sql.Length);
                continue;
            }

            break;
        }

        int start = i;
        while (i < sql.Length && char.IsLetter(sql[i])) i++;
        return sql[start..i];
    }

    private static IEnumerable<string> SplitStatements(string sql)
    {
        int start = 0;
        bool hasCode = false;
        bool inSingleQuote = false;
        bool inDoubleQuote = false;
        bool inLineComment = false;
        bool inBlockComment = false;

        for (int i = 0; i < sql.Length; i++)
        {
            char c = sql[i];
            char next = i + 1 < sql.Length ? sql[i + 1] : '\0';

            if (inLineComment)
            {
                if (c == '\n') inLineComment = false;
                continue;
            }

            if (inBlockComment)
            {
                if (c == '*' && next == '/')
                {
                    inBlockComment = false;
                    i++;
                }
                continue;
            }

            if (inSingleQuote)
            {
                if (c == '\'')
                {
                    if (next == '\'') i++;
                    else inSingleQuote = false;
                }
                continue;
            }

            if (inDoubleQuote)
            {
                if (c == '"')
                {
                    if (next == '"') i++;
                    else inDoubleQuote = false;
                }
                continue;
            }

            if (c == '-' && next == '-')
            {
                inLineComment = true;
                i++;
                continue;
            }

            if (c == '/' && next == '*')
            {
                inBlockComment = true;
                i++;
                continue;
            }

            if ((c == 'q' || c == 'Q') && next == '\'' && i + 2 < sql.Length)
            {
                hasCode = true;
                char openDelim = sql[i + 2];
                char closeDelim = openDelim switch
                {
                    '[' => ']',
                    '(' => ')',
                    '{' => '}',
                    '<' => '>',
                    _ => openDelim
                };

                i += 3;
                while (i + 1 < sql.Length && !(sql[i] == closeDelim && sql[i + 1] == '\''))
                {
                    i++;
                }

                if (i + 1 < sql.Length) i++;
                continue;
            }

            if (c == '\'')
            {
                inSingleQuote = true;
                hasCode = true;
                continue;
            }

            if (c == '"')
            {
                inDoubleQuote = true;
                hasCode = true;
                continue;
            }

            if (c == ';')
            {
                if (hasCode)
                {
                    yield return sql[start..i].Trim();
                }

                start = i + 1;
                hasCode = false;
                continue;
            }

            if (!char.IsWhiteSpace(c))
            {
                hasCode = true;
            }
        }

        if (hasCode)
        {
            yield return sql[start..].Trim();
        }
    }
}

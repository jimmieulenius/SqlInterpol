using System.Data;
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
        $"Data Source=localhost:1521/FREEPDB1;User Id=sqlinterpol_user;Password={SqlFixtureConfig.DbPassword};Statement Cache Size=0;";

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
            return int.TryParse(ds[(colonIdx + 1)..].Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int port)
                && port > 0 && !string.IsNullOrEmpty(host)
                ? (host, port)
                : null;
        }

        return hasServiceSlash && !string.IsNullOrEmpty(ds) ? (ds.Trim(), 1521) : null;
    }

    protected override IDbConnection CreateConnection() =>
        new OracleConnection(ConnectionString);

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.Oracle(options);

    /// <summary>
    /// Opens the Oracle E2E connection and grants the application test user the privileges required
    /// to create and drop test schemas, tables, views, and sequences.
    /// </summary>
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        if (Connection is OracleConnection oracleConnection)
        {
            await EnsureAppUserPrivilegesAsync(oracleConnection);
        }
    }

    private static async Task EnsureAppUserPrivilegesAsync(OracleConnection appConnection)
    {
        var sysCs = $"Data Source=localhost:1521/FREEPDB1;User Id=sys;Password={SqlFixtureConfig.DbPassword};DBA Privilege=SYSDBA;";
        await using (var sysConn = new OracleConnection(sysCs))
        {
            await sysConn.OpenAsync();

            // Intentionally broad for ephemeral E2E test containers so seed scripts and
            // ResetDatabase() can freely create/drop test schemas, tables, views, and sequences.
            await using var grantCmd = sysConn.CreateCommand();
            grantCmd.CommandText = "GRANT DBA TO SQLINTERPOL_USER";
            await grantCmd.ExecuteNonQueryAsync();
        }

        // Activate newly granted role on the already-open application connection
        await using var roleCmd = appConnection.CreateCommand();
        roleCmd.CommandText = "SET ROLE ALL";
        await roleCmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Drops any test-created Oracle users (schemas) and purges all tables, views,
    /// and sequences owned by the primary test user.
    /// </summary>
    private const int MaxOpenCursorsErrorNumber = 1000;
    private const int SessionRecycleInterval = 25;
    private int _resetCount;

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
        if (oracleConnection.State != ConnectionState.Closed)
        {
            oracleConnection.Close();
        }

        OracleConnection.ClearPool(oracleConnection);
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

        // 2. Drop all user tables, views, and sequences in SQLINTERPOL_USER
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

        // Execute PL/SQL anonymous blocks and stored program DDL verbatim without splitting on internal semicolons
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
                    if (next == '\'') i++; // Escaped quote ''
                    else inSingleQuote = false;
                }
                continue;
            }

            if (inDoubleQuote)
            {
                if (c == '"')
                {
                    if (next == '"') i++; // Escaped quote ""
                    else inDoubleQuote = false;
                }
                continue;
            }

            // Comment openings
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

            // Oracle alternative quoting: q'[...]', q'(...)', q'{...}', q'<...>', q'!...!'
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

                if (i + 1 < sql.Length) i++; // Advance onto closing quote
                continue;
            }

            // Quote openings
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

            // Statement terminator outside strings and comments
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
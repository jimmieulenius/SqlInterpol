using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for SQL Server, handling connection setup, full schema/object resets,
/// and multi-batch script execution split on <c>GO</c> separators.
/// </summary>
public class SqlServerFixture : SqlFixtureBase
{
    // Matches bare GO and the count variant GO n (e.g. GO 5).
    // Uses a non-capturing group so Regex.Split does not emit the count as a separate batch.
    private static readonly Regex GoBatchSeparator = new(
        @"^\s*GO(?:\s+\d+)?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    protected override SqlDialectKind Dialect => SqlDialectKind.SqlServer;

    protected override string DefaultConnectionString =>
        $"Server=localhost,1433;User Id=sa;Password={SqlFixtureConfig.DbPassword};TrustServerCertificate=True;";

    protected override (string Host, int Port)? ResolveTcpEndpoint(string connectionString)
    {
        var csb = new SqlConnectionStringBuilder(connectionString);
        var server = csb.DataSource?.Trim();
        if (string.IsNullOrEmpty(server) || server.Contains('\\') || server.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
            return null;

        if (server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
            server = server[4..].Trim();

        int port = 1433;
        int commaIdx = server.IndexOf(',');
        if (commaIdx >= 0)
        {
            if (!int.TryParse(server[(commaIdx + 1)..].Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out port) || port <= 0)
                return null;
            server = server[..commaIdx].Trim();
        }

        if (server is "." or "(local)")
            server = "localhost";

        return string.IsNullOrEmpty(server) ? null : (server, port);
    }

    protected override IDbConnection CreateConnection() =>
        new SqlConnection(ConnectionString);

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.SqlServer(options);

    /// <summary>
    /// Drops all foreign keys, views, user tables, and non-<c>dbo</c> user schemas in the SQL Server test database.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not SqlConnection sqlConnection)
            return;

        using var cmd = sqlConnection.CreateCommand();
        cmd.CommandText = """
            -- 1. Drop foreign keys across all non-system schemas so tables can be dropped in any order
            DECLARE @sql NVARCHAR(MAX) = N'';

            SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id))
                         + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';' + CHAR(13)
            FROM sys.foreign_keys
            WHERE SCHEMA_NAME(schema_id) NOT IN (N'sys', N'INFORMATION_SCHEMA', N'guest')
              AND SCHEMA_NAME(schema_id) NOT LIKE N'db\_%' ESCAPE '\';

            -- 1b. Drop user stored procedures in non-system schemas
            SELECT @sql += N'DROP PROCEDURE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(p.name) + N';' + CHAR(13)
            FROM sys.procedures p
            INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
            WHERE p.is_ms_shipped = 0
              AND s.name NOT IN (N'sys', N'INFORMATION_SCHEMA', N'guest')
              AND s.name NOT LIKE N'db\_%' ESCAPE '\';

            -- 2. Drop views in non-system schemas
            SELECT @sql += N'DROP VIEW ' + QUOTENAME(s.name) + N'.' + QUOTENAME(v.name) + N';' + CHAR(13)
            FROM sys.views v
            INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
            WHERE v.is_ms_shipped = 0
              AND s.name NOT IN (N'sys', N'INFORMATION_SCHEMA', N'guest')
              AND s.name NOT LIKE N'db\_%' ESCAPE '\';

            -- 3. Drop user tables in non-system schemas
            SELECT @sql += N'DROP TABLE ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';' + CHAR(13)
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0
              AND s.name NOT IN (N'sys', N'INFORMATION_SCHEMA', N'guest')
              AND s.name NOT LIKE N'db\_%' ESCAPE '\';

            IF LEN(@sql) > 0
                EXEC sp_executesql @sql;

            -- 4. Now that objects are dropped, drop empty non-dbo user schemas (keep dbo intact)
            SET @sql = N'';

            SELECT @sql += N'DROP SCHEMA ' + QUOTENAME(s.name) + N';' + CHAR(13)
            FROM sys.schemas s
            WHERE s.schema_id >= 5
              AND s.schema_id < 16384
              AND s.name <> N'dbo'
              AND NOT EXISTS (SELECT 1 FROM sys.objects o WHERE o.schema_id = s.schema_id);

            IF LEN(@sql) > 0
                EXEC sp_executesql @sql;
            """;

        cmd.ExecuteNonQuery();
    }

    protected override void ExecuteSql(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return;

        if (Connection is not { } connection)
            throw new InvalidOperationException("SQL Server database connection is not initialized.");

        foreach (var batch in GoBatchSeparator.Split(sql))
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;

            using var cmd = connection.CreateCommand();
            cmd.CommandText = batch;
            cmd.ExecuteNonQuery();
        }
    }
}
using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Framework;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqlServer;

[CollectionDefinition("SqlServer E2E", DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
}

public class SqlServerFixture : E2EDatabaseTestSuiteBase
{
    // Matches bare GO and the count variant GO n (e.g. GO 5).
    // The count is intentionally ignored — seed scripts execute each batch exactly once.
    private static readonly Regex GoBatchSeparator = new(
        @"^\s*GO(\s+\d+)?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    protected override SqlDialectKind Dialect => SqlDialectKind.SqlServer;

    protected override IDbConnection CreateConnection() =>
        new SqlConnection(E2EConfig.GetConnectionString(SqlDialectKind.SqlServer));

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.SqlServer(options);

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
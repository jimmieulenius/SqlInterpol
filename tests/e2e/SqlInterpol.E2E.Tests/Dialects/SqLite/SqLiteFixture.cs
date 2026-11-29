using System.Data;
using Microsoft.Data.Sqlite;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Framework;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[CollectionDefinition("SQLite E2E", DisableParallelization = true)]
public sealed class SqLiteCollection : ICollectionFixture<SqLiteFixture>;

public sealed class SqLiteFixture : E2EDatabaseTestSuiteBase
{
    protected override SqlDialectKind Dialect => SqlDialectKind.SqLite;

    protected override IDbConnection CreateConnection() =>
        new SqliteConnection(E2EConfig.GetConnectionString(SqlDialectKind.SqLite));

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.SqLite(options);

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        // Enforce foreign key constraints to match other relational engines
        ExecuteSql("PRAGMA foreign_keys = ON;");
    }

    public override void ResetDatabase()
    {
        if (Connection is not SqliteConnection sqliteConnection)
            return;

        // 1. Detach any test-created schemas (ATTACH DATABASE ':memory:' AS "...")
        var attachedSchemas = new List<string>();
        using (var dbListCmd = sqliteConnection.CreateCommand())
        {
            dbListCmd.CommandText = "PRAGMA database_list;";
            using var reader = dbListCmd.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(1);
                if (!string.Equals(name, "main", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(name, "temp", StringComparison.OrdinalIgnoreCase))
                {
                    attachedSchemas.Add(name);
                }
            }
        }

        foreach (var schema in attachedSchemas)
        {
            using var detachCmd = sqliteConnection.CreateCommand();
            detachCmd.CommandText = $"DETACH DATABASE \"{schema.Replace("\"", "\"\"")}\";";
            detachCmd.ExecuteNonQuery();
        }

        // 2. Drop all user views and tables in main
        ExecuteSql("PRAGMA foreign_keys = OFF;");
        try
        {
            var views = new List<string>();
            var tables = new List<string>();

            using (var listCmd = sqliteConnection.CreateCommand())
            {
                listCmd.CommandText = """
                    SELECT type, name
                    FROM sqlite_master
                    WHERE type IN ('table', 'view')
                      AND name NOT LIKE 'sqlite_%';
                    """;

                using var reader = listCmd.ExecuteReader();
                while (reader.Read())
                {
                    var type = reader.GetString(0);
                    var name = reader.GetString(1);
                    if (type == "view") views.Add(name);
                    else tables.Add(name);
                }
            }

            foreach (var view in views)
            {
                using var dropCmd = sqliteConnection.CreateCommand();
                dropCmd.CommandText = $"DROP VIEW IF EXISTS \"{view.Replace("\"", "\"\"")}\";";
                dropCmd.ExecuteNonQuery();
            }

            foreach (var table in tables)
            {
                using var dropCmd = sqliteConnection.CreateCommand();
                dropCmd.CommandText = $"DROP TABLE IF EXISTS \"{table.Replace("\"", "\"\"")}\";";
                dropCmd.ExecuteNonQuery();
            }
        }
        finally
        {
            ExecuteSql("PRAGMA foreign_keys = ON;");
        }
    }

    protected override void ExecuteSql(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return;

        if (Connection is not { } connection)
            throw new InvalidOperationException("SQLite database connection is not initialized.");

        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
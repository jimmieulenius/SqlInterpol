using System.Data;
using Microsoft.Data.Sqlite;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for SQLite, handling in-memory connection setup,
/// foreign key enforcement, and full schema resets including detached auxiliary databases.
/// </summary>
public sealed class SqLiteFixture : SqlFixtureBase
{
    protected override SqlDialectKind Dialect => SqlDialectKind.SqLite;

    protected override string DefaultConnectionString => "Data Source=:memory:";

    protected override IDbConnection CreateConnection() =>
        new SqliteConnection(ConnectionString);

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.SqLite(options);

    /// <summary>
    /// Opens the SQLite E2E connection and enables foreign key constraint enforcement.
    /// </summary>
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        // Enforce foreign key constraints to match other relational engines
        ExecuteSql("PRAGMA foreign_keys = ON;");
    }

    /// <summary>
    /// Detaches any test-created auxiliary databases and drops all user views and tables in <c>main</c>.
    /// </summary>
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
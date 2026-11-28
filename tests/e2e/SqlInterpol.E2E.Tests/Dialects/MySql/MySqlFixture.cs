using System.Data;
using MySqlConnector;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Framework;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[CollectionDefinition("MySql E2E", DisableParallelization = true)]
public sealed class MySqlCollection : ICollectionFixture<MySqlFixture>
{
}

public class MySqlFixture : E2EDatabaseTestSuiteBase
{
    private static readonly HashSet<string> SystemSchemas = new(StringComparer.OrdinalIgnoreCase)
    {
        "information_schema",
        "mysql",
        "performance_schema",
        "sys"
    };

    protected override SqlDialectKind Dialect => SqlDialectKind.MySql;

    protected override IDbConnection CreateConnection() =>
        new MySqlConnection(E2EConfig.GetConnectionString(SqlDialectKind.MySql));

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.MySql(options);

    public override async Task ResetDatabaseAsync()
    {
        if (Connection is not MySqlConnection mySqlConnection)
            return;

        var defaultDb = E2EConfig.DbName;
        var extraSchemas = new List<string>();

        await using (var schemaCmd = mySqlConnection.CreateCommand())
        {
            schemaCmd.CommandText = "SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA;";
            await using var reader = await schemaCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var schemaName = reader.GetString(0);
                if (!SystemSchemas.Contains(schemaName) &&
                    !string.Equals(schemaName, defaultDb, StringComparison.OrdinalIgnoreCase))
                {
                    extraSchemas.Add(schemaName);
                }
            }
        }

        await using var resetCmd = mySqlConnection.CreateCommand();
        var dropExtraSql = string.Join(
            "\n",
            extraSchemas.Select(s => $"DROP SCHEMA IF EXISTS `{s.Replace("`", "``")}`;"));

        var escapedDb = defaultDb.Replace("`", "``");
        resetCmd.CommandText = $"""
            SET FOREIGN_KEY_CHECKS = 0;
            {dropExtraSql}
            DROP DATABASE IF EXISTS `{escapedDb}`;
            CREATE DATABASE `{escapedDb}`;
            USE `{escapedDb}`;
            SET FOREIGN_KEY_CHECKS = 1;
            """;

        await resetCmd.ExecuteNonQueryAsync();
    }
}
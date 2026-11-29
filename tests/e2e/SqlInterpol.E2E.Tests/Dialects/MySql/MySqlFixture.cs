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

    public override void ResetDatabase()
    {
        if (Connection is not MySqlConnection mysqlConnection)
            return;

        var dbName = E2EConfig.DbName;
        var extraDatabases = new List<string>();

        using (var listCmd = mysqlConnection.CreateCommand())
        {
            listCmd.CommandText = """
                SELECT SCHEMA_NAME
                FROM INFORMATION_SCHEMA.SCHEMATA
                WHERE SCHEMA_NAME NOT IN ('mysql', 'information_schema', 'performance_schema', 'sys')
                """;

            using var reader = listCmd.ExecuteReader();
            while (reader.Read())
            {
                var schema = reader.GetString(0);
                if (!string.Equals(schema, dbName, StringComparison.OrdinalIgnoreCase))
                {
                    extraDatabases.Add(schema);
                }
            }
        }

        foreach (var schema in extraDatabases)
        {
            using var dropExtraCmd = mysqlConnection.CreateCommand();
            dropExtraCmd.CommandText = $"DROP DATABASE IF EXISTS `{schema.Replace("`", "``")}`;";
            dropExtraCmd.ExecuteNonQuery();
        }

        var escapedDb = dbName.Replace("`", "``");
        using var resetCmd = mysqlConnection.CreateCommand();
        resetCmd.CommandText = $"""
            DROP DATABASE IF EXISTS `{escapedDb}`;
            CREATE DATABASE `{escapedDb}`;
            USE `{escapedDb}`;
            """;

        resetCmd.ExecuteNonQuery();
    }
}
using System.Data;
using MySqlConnector;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for MySQL, handling connection setup and full schema resets
/// across the test database and any auxiliary test schemas.
/// </summary>
public class MySqlFixture : SqlFixtureBase
{
    static MySqlFixture()
    {
        SqlInterpol.AdoNet.SqlInterpolAdoNetExtensions.BinderStrategyResolvers.Add(
            static commandType => typeof(MySqlCommand).IsAssignableFrom(commandType) ||
                                  commandType.Name == "MySqlCommand"
                ? MySqlParameterBinderStrategy.Instance
                : null);
    }

    protected override SqlDialectKind Dialect => SqlDialectKind.MySql;

    protected override string DefaultConnectionString =>
        $"Server=localhost;Port=3306;Database={SqlFixtureConfig.DbName};Uid=root;Pwd={SqlFixtureConfig.DbPassword};AllowUserVariables=True;";

    protected override (string Host, int Port)? ResolveTcpEndpoint(string connectionString)
    {
        var csb = new MySqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(csb.Server) || csb.Server.Contains(',') || csb.Server.Contains('/'))
            return null;

        return (csb.Server.Trim(), csb.Port > 0 ? (int)csb.Port : 3306);
    }

    protected override IDbConnection CreateConnection() =>
        new MySqlConnection(ConnectionString);

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.MySql(options);

    /// <summary>
    /// Drops any non-system schemas created during test execution and recreates the primary MySQL test database.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not MySqlConnection mysqlConnection)
            return;

        var dbName = SqlFixtureConfig.DbName;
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
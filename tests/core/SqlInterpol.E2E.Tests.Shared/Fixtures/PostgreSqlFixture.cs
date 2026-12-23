using System.Data;
using Npgsql;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// Live E2E database fixture for PostgreSQL, handling connection setup and full schema resets
/// by dropping all non-system schemas and recreating <c>public</c>.
/// </summary>
public class PostgreSqlFixture : SqlFixtureBase
{
    protected override SqlDialectKind Dialect => SqlDialectKind.PostgreSql;

    protected override string DefaultConnectionString =>
        $"Host=localhost;Port=5432;Database={SqlFixtureConfig.DbName};Username={SqlFixtureConfig.DbUser ?? "postgres"};Password={SqlFixtureConfig.DbPassword};";

    protected override (string Host, int Port)? ResolveTcpEndpoint(string connectionString)
    {
        var csb = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(csb.Host) || csb.Host.Contains(',') || csb.Host.Contains('/'))
            return null;

        return (csb.Host.Trim(), csb.Port > 0 ? csb.Port : 5432);
    }

    protected override IDbConnection CreateConnection() =>
        new NpgsqlConnection(ConnectionString);

    protected override SqlBuilder ConfigureBuilder(SqlInterpolOptions? options = null) =>
        SqlBuilder.PostgreSql(options);

    /// <summary>
    /// Drops all non-system schemas in the PostgreSQL test database and recreates the <c>public</c> schema.
    /// </summary>
    public override void ResetDatabase()
    {
        if (Connection is not NpgsqlConnection npgsqlConnection)
            return;

        using var cmd = npgsqlConnection.CreateCommand();
        cmd.CommandText = """
            DO $$
            DECLARE
                r RECORD;
            BEGIN
                FOR r IN (
                    SELECT nspname
                    FROM pg_namespace
                    WHERE nspname NOT LIKE 'pg_%'
                      AND nspname <> 'information_schema'
                ) LOOP
                    EXECUTE 'DROP SCHEMA IF EXISTS ' || quote_ident(r.nspname) || ' CASCADE';
                END LOOP;
            END $$;
            CREATE SCHEMA public;
            """;

        cmd.ExecuteNonQuery();
    }
}
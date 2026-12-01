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

    protected override IDbConnection CreateConnection() =>
        new NpgsqlConnection(SqlFixtureConfig.GetConnectionString(SqlDialectKind.PostgreSql));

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
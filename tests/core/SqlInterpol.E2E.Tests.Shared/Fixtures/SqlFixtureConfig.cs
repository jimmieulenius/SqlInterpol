using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Provides environment-based database credentials and connection strings for live E2E dialect fixtures.
/// </summary>
public static class SqlFixtureConfig
{
    /// <summary>
    /// Gets the optional database username override from the <c>E2E_DB_USER</c> environment variable,
    /// or <see langword="null"/> when unset so each dialect uses its own default user.
    /// </summary>
    public static string? DbUser => GetEnv("E2E_DB_USER");

    /// <summary>
    /// Gets the database password from the <c>E2E_DB_PASSWORD</c> environment variable,
    /// defaulting to <c>Password123!</c>.
    /// </summary>
    public static string DbPassword => GetEnv("E2E_DB_PASSWORD") ?? "Password123!";

    /// <summary>
    /// Gets the target database name from the <c>E2E_DB_NAME</c> environment variable,
    /// defaulting to <c>sqlinterpol_test</c>.
    /// </summary>
    public static string DbName => GetEnv("E2E_DB_NAME") ?? "sqlinterpol_test";

    /// <summary>
    /// Resolves the live connection string for the specified <paramref name="dialect"/>,
    /// preferring a <c>ConnectionStrings__{Dialect}</c> environment variable override when present.
    /// </summary>
    /// <param name="dialect">The target SQL dialect.</param>
    /// <returns>The resolved ADO.NET connection string.</returns>
    /// <exception cref="NotSupportedException">Thrown when <paramref name="dialect"/> is not supported by the E2E harness.</exception>
    public static string GetConnectionString(SqlDialectKind dialect) => dialect switch
    {
        _ when dialect == SqlDialectKind.Firebird => GetEnv("ConnectionStrings__Firebird")
            ?? $"User=sysdba;Password={GetEnv("E2E_FIREBIRD_PASSWORD") ?? "masterkey"};Database=/firebird/data/test.fdb;DataSource=localhost;Port=3050;Dialect=3;Pooling=false;",

        _ when dialect == SqlDialectKind.MySql => GetEnv("ConnectionStrings__MySql")
            ?? $"Server=localhost;Port=3306;Database={DbName};Uid=root;Pwd={DbPassword};AllowUserVariables=True;",

        _ when dialect == SqlDialectKind.Oracle => GetEnv("ConnectionStrings__Oracle")
            ?? $"Data Source=localhost:1521/FREEPDB1;User Id=sqlinterpol_user;Password={DbPassword};Statement Cache Size=0;",

        _ when dialect == SqlDialectKind.PostgreSql => GetEnv("ConnectionStrings__PostgreSql")
            ?? $"Host=localhost;Port=5432;Database={DbName};Username={DbUser ?? "postgres"};Password={DbPassword};",

        _ when dialect == SqlDialectKind.SqLite => GetEnv("ConnectionStrings__SqLite")
            ?? "Data Source=:memory:",

        _ when dialect == SqlDialectKind.SqlServer => GetEnv("ConnectionStrings__SqlServer")
            ?? $"Server=localhost,1433;User Id=sa;Password={DbPassword};TrustServerCertificate=True;",

        _ => throw new NotSupportedException($"Dialect {dialect} is not supported in E2E tests.")
    };

    private static string? GetEnv(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
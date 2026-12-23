using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Provides environment-based database credentials and connection-string override resolution
/// for live E2E dialect fixtures without hardcoding dialect-specific branches.
/// </summary>
public static class SqlFixtureConfig
{
    /// <summary>
    /// Gets the optional database username override from the <c>E2E_DB_USER</c> environment variable,
    /// or <see langword="null"/> when unset so each dialect fixture uses its own default user.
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
    /// Resolves the live connection string for <paramref name="dialect"/>, preferring a
    /// <c>ConnectionStrings__{Dialect}</c> environment variable override when set.
    /// </summary>
    public static string ResolveConnectionString(SqlDialectKind dialect, string defaultConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultConnectionString);
        return GetEnv($"ConnectionStrings__{dialect.Value}") ?? defaultConnectionString;
    }

    /// <summary>
    /// Reads a non-empty environment variable by <paramref name="name"/>, returning <see langword="null"/> when unset or whitespace.
    /// </summary>
    public static string? GetEnv(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

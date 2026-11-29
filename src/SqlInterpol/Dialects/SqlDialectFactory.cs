using System.Data;

namespace SqlInterpol.Dialects;

/// <summary>
/// Resolves <see cref="ISqlDialect"/> instances from EF Core / ADO.NET provider names
/// and <see cref="IDbConnection"/> runtime types without introducing provider package dependencies.
/// </summary>
public static class SqlDialectFactory
{
    private sealed record DialectEntry(
        ISqlDialect Dialect,
        Func<Type, bool> MatchesConnectionType,
        string[] ProviderNames);

    private static readonly DialectEntry[] BuiltInDialects =
    [
        new(
            new SqlServerDialect(),
            static t => t.Name == "SqlConnection" && t.Namespace is "Microsoft.Data.SqlClient" or "System.Data.SqlClient",
            ["Microsoft.EntityFrameworkCore.SqlServer"]),
        new(
            new PostgreSqlDialect(),
            static t => t.Name == "NpgsqlConnection",
            ["Npgsql.EntityFrameworkCore.PostgreSQL"]),
        new(
            new SqLiteDialect(),
            static t => t.Name == "SqliteConnection",
            ["Microsoft.EntityFrameworkCore.Sqlite"]),
        new(
            new MySqlDialect(),
            static t => t.Name == "MySqlConnection",
            ["Pomelo.EntityFrameworkCore.MySql", "MySql.EntityFrameworkCore", "MySql.Data.EntityFrameworkCore"]),
        new(
            new OracleDialect(),
            static t => t.Name == "OracleConnection",
            ["Oracle.EntityFrameworkCore"]),
        new(
            new FirebirdDialect(),
            static t => t.Name == "FbConnection",
            ["FirebirdSql.EntityFrameworkCore.Firebird"]),
    ];

    /// <summary>
    /// Custom resolvers for mapping EF Core or ADO.NET provider names to an <see cref="ISqlDialect"/>.
    /// Checked before built-in provider mappings.
    /// </summary>
    public static IList<Func<string, ISqlDialect?>> ProviderResolvers { get; } = new List<Func<string, ISqlDialect?>>();

    /// <summary>
    /// Custom resolvers for mapping <see cref="IDbConnection"/> types to an <see cref="ISqlDialect"/>.
    /// Checked across the full connection type hierarchy before built-in connection mappings.
    /// </summary>
    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers { get; } = new List<Func<Type, ISqlDialect?>>();

    /// <summary>
    /// Attempts to resolve an <see cref="ISqlDialect"/> from a provider name (e.g. EF Core's <c>Database.ProviderName</c>).
    /// </summary>
    public static ISqlDialect? TryResolveProvider(string? providerName)
    {
        if (string.IsNullOrEmpty(providerName))
            return null;

        foreach (var resolver in ProviderResolvers)
        {
            if (resolver(providerName) is { } customDialect)
                return customDialect;
        }

        foreach (var entry in BuiltInDialects)
        {
            if (entry.ProviderNames.Contains(providerName, StringComparer.Ordinal))
                return entry.Dialect;
        }

        return null;
    }

    /// <summary>
    /// Attempts to resolve an <see cref="ISqlDialect"/> by walking the runtime type hierarchy of <paramref name="connection"/>
    /// so connection wrappers (MiniProfiler, OpenTelemetry, etc.) are handled transparently.
    /// </summary>
    public static ISqlDialect? TryResolveConnection(IDbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        // 1. Check custom resolvers across the full type hierarchy first
        for (var type = connection.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var resolver in ConnectionResolvers)
            {
                if (resolver(type) is { } customDialect)
                    return customDialect;
            }
        }

        // 2. Fall back to built-in connection type matchers
        for (var type = connection.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var entry in BuiltInDialects)
            {
                if (entry.MatchesConnectionType(type))
                    return entry.Dialect;
            }
        }

        return null;
    }
}
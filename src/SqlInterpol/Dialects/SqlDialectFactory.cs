using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using SqlInterpol.AdoNet;
using SqlInterpol.Infrastructure;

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

    private static readonly ThreadSafeResolverList<Func<string, ISqlDialect?>> _providerResolvers = new();
    private static readonly ThreadSafeResolverList<Func<Type, ISqlDialect?>> _connectionResolvers = new();

    /// <summary>
    /// Custom resolvers for mapping EF Core or ADO.NET provider names to an <see cref="ISqlDialect"/>.
    /// Checked before built-in provider mappings.
    /// </summary>
    public static IList<Func<string, ISqlDialect?>> ProviderResolvers => _providerResolvers;

    /// <summary>
    /// Custom resolvers for mapping <see cref="IDbConnection"/> types to an <see cref="ISqlDialect"/>.
    /// Checked across the full connection type hierarchy before built-in connection mappings.
    /// </summary>
    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers => _connectionResolvers;

    /// <summary>
    /// Attempts to resolve an <see cref="ISqlDialect"/> from a provider name (e.g. EF Core's <c>Database.ProviderName</c>).
    /// </summary>
    public static ISqlDialect? TryResolveProvider(string? providerName)
    {
        if (string.IsNullOrEmpty(providerName))
            return null;

        var custom = _providerResolvers.Snapshot;
        for (int i = 0; i < custom.Length; i++)
        {
            if (custom[i](providerName) is { } customDialect)
                return customDialect;
        }

        for (int i = 0; i < BuiltInDialects.Length; i++)
        {
            if (BuiltInDialects[i].ProviderNames.Contains(providerName, StringComparer.Ordinal))
                return BuiltInDialects[i].Dialect;
        }

        return null;
    }

    /// <summary>
    /// Attempts to resolve an <see cref="ISqlDialect"/> by walking the runtime type hierarchy of <paramref name="connection"/>
    /// so connection wrappers (MiniProfiler, OpenTelemetry, etc.) are handled transparently.
    /// </summary>
    private static readonly string[] WrapperConnectionPropertyNames =
    [
        "InnerConnection",
        "WrappedConnection",
        "UnderlyingConnection"
    ];

    public static ISqlDialect? TryResolveConnection(IDbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var factoryCustom = _connectionResolvers.Snapshot;
        var adoCustom = SqlInterpolAdoNetExtensions.ConnectionResolversSnapshot;

        IDbConnection? current = connection;
        for (int depth = 0; current is not null && depth < 8; depth++)
        {
            // 1. Check custom resolvers across the current connection's type hierarchy first
            if (factoryCustom.Length > 0 || adoCustom.Length > 0)
            {
                for (var type = current.GetType(); type != null && type != typeof(object); type = type.BaseType)
                {
                    for (int i = 0; i < factoryCustom.Length; i++)
                    {
                        if (factoryCustom[i](type) is { } customDialect)
                            return customDialect;
                    }

                    for (int i = 0; i < adoCustom.Length; i++)
                    {
                        if (adoCustom[i](type) is { } customDialect)
                            return customDialect;
                    }
                }
            }

            // 2. Check built-in connection type matchers across the current connection's type hierarchy
            for (var type = current.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                for (int i = 0; i < BuiltInDialects.Length; i++)
                {
                    if (BuiltInDialects[i].MatchesConnectionType(type))
                        return BuiltInDialects[i].Dialect;
                }
            }

            // 3. Unwrap decorator DbConnection wrappers (e.g. MiniProfiler / OpenTelemetry)
            var next = TryGetWrappedConnection(current);
            if (next is null || ReferenceEquals(next, current))
                break;

            current = next;
        }

        return null;
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "Best-effort reflection fallback for third-party DbConnection decorator wrappers; custom ConnectionResolvers remain AOT-safe.")]
    private static IDbConnection? TryGetWrappedConnection(IDbConnection connection)
    {
        var type = connection.GetType();
        for (int i = 0; i < WrapperConnectionPropertyNames.Length; i++)
        {
            var prop = type.GetProperty(
                WrapperConnectionPropertyNames[i],
                BindingFlags.Public | BindingFlags.Instance);
            if (prop is not null &&
                prop.GetIndexParameters().Length == 0 &&
                typeof(IDbConnection).IsAssignableFrom(prop.PropertyType) &&
                prop.GetValue(connection) is IDbConnection inner)
            {
                return inner;
            }
        }

        return null;
    }
}

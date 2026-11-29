using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Dapper;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Schema;

namespace SqlInterpol.Dapper;

public static class SqlInterpolDapperExtensions
{
    /// <summary>
    /// Resolvers for mapping <see cref="IDbConnection"/> types to a SQL dialect.
    /// Backed by <see cref="SqlDialectFactory.ConnectionResolvers"/> so registrations are shared across Dapper and EF Core.
    /// </summary>
    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers => SqlDialectFactory.ConnectionResolvers;

    public static SqlBuilder CreateSqlBuilder(this IDbConnection connection, SqlInterpolOptions? options = null)
    {
        var dialect = SqlDialectFactory.TryResolveConnection(connection)
            ?? throw new NotSupportedException(
                $"The connection type '{connection.GetType().Name}' is not automatically mapped to a known SQL dialect. " +
                "Instantiate SqlBuilder manually and provide a custom ISqlDialect, or register a custom resolver using SqlDialectFactory.ConnectionResolvers.Add().");

        return new SqlBuilder(dialect, options);
    }

    /// <summary>
    /// Registers a Dapper <see cref="CustomPropertyTypeMap"/> for <typeparamref name="T"/> using
    /// <see cref="SqlMetadataRegistry"/> so <c>[SqlColumn]</c> overrides map cleanly to entity properties.
    /// </summary>
    [RequiresUnreferencedCode("Column metadata is resolved via SqlMetadataRegistry and reflection, which may be trimmed in Native AOT.")]
    public static void MapSqlEntity<T>()
    {
        var metadata = SqlMetadataRegistry.GetMetadata<T>();
        var columnToProperty = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);

        foreach (var (propertyInfo, columnName) in metadata.Columns)
        {
            columnToProperty[columnName] = propertyInfo;
        }

        SqlMapper.SetTypeMap(
            typeof(T),
            new CustomPropertyTypeMap(
                typeof(T),
                (type, columnName) =>
                    columnToProperty.TryGetValue(columnName, out var prop)
                        ? prop
                        : type.GetProperty(columnName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)!));
    }

    private static DynamicParameters? ToParametersOrNull(SqlQueryResult result) =>
        result.Parameters.Count == 0 ? null : ToDynamicParameters(result);

    private static CommandDefinition ToCommandDefinition(
        SqlQueryResult result,
        IDbTransaction? transaction,
        int? commandTimeout,
        CommandType? commandType,
        CancellationToken cancellationToken) =>
        new(
            commandText: result.Sql,
            parameters: ToParametersOrNull(result),
            transaction: transaction,
            commandTimeout: commandTimeout,
            commandType: commandType,
            cancellationToken: cancellationToken);

    // Extends IDbConnection to match native Dapper syntax perfectly
    public static Task<IEnumerable<T>> QueryAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.QueryAsync<T>(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static Task<T?> QueryFirstOrDefaultAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.QueryFirstOrDefaultAsync<T?>(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static Task<T> QuerySingleAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.QuerySingleAsync<T>(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static Task<T?> QuerySingleOrDefaultAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.QuerySingleOrDefaultAsync<T?>(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static Task<int> ExecuteAsync(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.ExecuteAsync(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static Task<T?> ExecuteScalarAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.ExecuteScalarAsync<T?>(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static SqlMapper.GridReader QueryMultiple(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.QueryMultiple(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static Task<SqlMapper.GridReader> QueryMultipleAsync(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        return connection.QueryMultipleAsync(
            ToCommandDefinition(result, transaction, commandTimeout, commandType, cancellationToken));
    }

    public static IEnumerable<T> Query<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        bool buffered = true,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.Query<T>(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            buffered,
            commandTimeout,
            commandType);
    }

    public static T? QueryFirstOrDefault<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.QueryFirstOrDefault<T>(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static T QuerySingle<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.QuerySingle<T>(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static T? QuerySingleOrDefault<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.QuerySingleOrDefault<T>(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static int Execute(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.Execute(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static T? ExecuteScalar<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        return connection.ExecuteScalar<T?>(
            result.Sql,
            ToParametersOrNull(result),
            transaction,
            commandTimeout,
            commandType);
    }

    public static DynamicParameters ToDynamicParameters(this SqlQueryResult result)
    {
        var dapperParams = new DynamicParameters();

        foreach (var kvp in result.Parameters)
        {
            dapperParams.Add(kvp.Key, kvp.Value);
        }

        return dapperParams;
    }
}
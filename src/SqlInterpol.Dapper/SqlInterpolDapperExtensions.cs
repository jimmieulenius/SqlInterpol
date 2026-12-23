using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Dapper;
using SqlInterpol.AdoNet;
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

    private static SqlQueryDynamicParameters? ToBinderParametersOrNull(
        SqlQueryResult result,
        IDbConnection connection,
        IDbTransaction? transaction) =>
        result.Parameters.Count == 0 ? null : new SqlQueryDynamicParameters(result, connection, transaction);

    private static CommandDefinition ToCommandDefinition(
        SqlQueryResult result,
        object? parameters,
        IDbTransaction? transaction,
        int? commandTimeout,
        CommandType? commandType,
        CancellationToken cancellationToken) =>
        new(
            commandText: result.Sql,
            parameters: parameters,
            transaction: transaction,
            commandTimeout: commandTimeout,
            commandType: commandType,
            cancellationToken: cancellationToken);

    // ── Async Execution Overloads ──────────────────────────────────────────────

    public static Task<IEnumerable<T>> QueryAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.QueryAsync<T>(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.QueryAsync<T>(cmd), dapperParams);
    }

    public static Task<T?> QueryFirstOrDefaultAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.QueryFirstOrDefaultAsync<T?>(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.QueryFirstOrDefaultAsync<T?>(cmd), dapperParams);
    }

    public static Task<T> QuerySingleAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.QuerySingleAsync<T>(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.QuerySingleAsync<T>(cmd), dapperParams);
    }

    public static Task<T?> QuerySingleOrDefaultAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.QuerySingleOrDefaultAsync<T?>(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.QuerySingleOrDefaultAsync<T?>(cmd), dapperParams);
    }

    public static Task<int> ExecuteAsync(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.ExecuteAsync(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.ExecuteAsync(cmd), dapperParams);
    }

    public static Task<T?> ExecuteScalarAsync<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null,
        CancellationToken cancellationToken = default)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var cmd = ToCommandDefinition(result, dapperParams, transaction, commandTimeout, commandType, cancellationToken);
        if (dapperParams is null || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return connection.ExecuteScalarAsync<T?>(cmd);

        return ExecuteAndEnsureOutputsAsync(connection.ExecuteScalarAsync<T?>(cmd), dapperParams);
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
            ToBinderParametersOrNull(result, connection, transaction),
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
            ToCommandDefinition(result, ToBinderParametersOrNull(result, connection, transaction), transaction, commandTimeout, commandType, cancellationToken));
    }

    // ── Sync Execution Overloads ───────────────────────────────────────────────

    public static IEnumerable<T> Query<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        bool buffered = true,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var rows = connection.Query<T>(result.Sql, dapperParams, transaction, buffered, commandTimeout, commandType);
        if (buffered && dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return rows;
    }

    public static T? QueryFirstOrDefault<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var row = connection.QueryFirstOrDefault<T>(result.Sql, dapperParams, transaction, commandTimeout, commandType);
        if (dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return row;
    }

    public static T QuerySingle<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var row = connection.QuerySingle<T>(result.Sql, dapperParams, transaction, commandTimeout, commandType);
        if (dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return row;
    }

    public static T? QuerySingleOrDefault<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var row = connection.QuerySingleOrDefault<T>(result.Sql, dapperParams, transaction, commandTimeout, commandType);
        if (dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return row;
    }

    public static int Execute(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var affected = connection.Execute(result.Sql, dapperParams, transaction, commandTimeout, commandType);
        if (dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return affected;
    }

    public static T? ExecuteScalar<T>(
        this IDbConnection connection,
        SqlQueryResult result,
        IDbTransaction? transaction = null,
        int? commandTimeout = null,
        CommandType? commandType = null)
    {
        var dapperParams = ToBinderParametersOrNull(result, connection, transaction);
        var scalar = connection.ExecuteScalar<T?>(result.Sql, dapperParams, transaction, commandTimeout, commandType);
        if (dapperParams is not null && SqlParameterBinder.HasOutputParameters(result.Parameters))
            dapperParams.EnsureOutputsRead();
        return scalar;
    }

    // ── Parameter Conversion & Output Sync ─────────────────────────────────────

    /// <summary>
    /// Converts <see cref="SqlQueryResult.Parameters"/> into a Dapper <see cref="DynamicParameters"/> bag,
    /// preserving direction, size, precision, scale, and gated <see cref="DbType"/> inference.
    /// </summary>
    public static DynamicParameters ToDynamicParameters(this SqlQueryResult result)
    {
        var dapperParams = new DynamicParameters();
        var span = result.Parameters.AsSpan();

        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            dapperParams.Add(
                name: p.Name,
                value: p.Value,
                dbType: SqlParameterBinder.ResolveDbType(in p),
                direction: p.Direction,
                size: p.Size,
                precision: p.Precision,
                scale: p.Scale);
        }

        return dapperParams;
    }

    /// <summary>
    /// Copies database-returned output parameter values from <paramref name="dapperParams"/>
    /// back into each bound <see cref="SqlQueryOutputParameter{T}"/> handle.
    /// </summary>
    public static void ReadOutputParameters(this SqlQueryResult result, DynamicParameters dapperParams)
    {
        var span = result.Parameters.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            if (p.IsOutput)
            {
                p.SetOutputValue(dapperParams.Get<object?>(p.Name));
            }
        }
    }

    private static async Task<TResult> ExecuteAndEnsureOutputsAsync<TResult>(
        Task<TResult> operation,
        SqlQueryDynamicParameters dapperParams)
    {
        var value = await operation.ConfigureAwait(false);
        dapperParams.EnsureOutputsRead();
        return value;
    }
}

using System.Data;
using System.Data.Common;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;

namespace SqlInterpol.AdoNet;

public static class SqlInterpolAdoNetExtensions
{
    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers { get; } = new List<Func<Type, ISqlDialect?>>();

    /// <summary>
    /// Optional provider strategy resolvers keyed by <see cref="DbCommand"/> runtime type
    /// (e.g. registering a provider-specific binding strategy for a custom <see cref="DbCommand"/> subclass).
    /// </summary>
    public static IList<Func<Type, IParameterBinderStrategy?>> BinderStrategyResolvers { get; } = new List<Func<Type, IParameterBinderStrategy?>>();

    /// <summary>
    /// Resolves a registered <see cref="IParameterBinderStrategy"/> matching <paramref name="command"/>'s type hierarchy,
    /// or <see langword="null"/> if none is registered.
    /// </summary>
    public static IParameterBinderStrategy? ResolveBinderStrategy(DbCommand command)
    {
        if (BinderStrategyResolvers.Count == 0) return null;

        var type = command.GetType();
        while (type != null && type != typeof(object))
        {
            for (int i = 0; i < BinderStrategyResolvers.Count; i++)
            {
                if (BinderStrategyResolvers[i](type) is IParameterBinderStrategy resolved)
                    return resolved;
            }
            type = type.BaseType;
        }
        return null;
    }

    public static SqlBuilder CreateSqlBuilder(this IDbConnection connection, SqlInterpolOptions? options = null)
        => new(DetectDialect(connection), options);

    public static (int BindStartIndex, bool HasOutputParams) BindParameters(
        this DbCommand command,
        SqlQueryResult result,
        ISqlDialect? dialect = null,
        IParameterBinderStrategy? strategy = null)
    {
        strategy ??= ResolveBinderStrategy(command);
        dialect ??= command.Connection is not null ? TryMatchConnectionHierarchy(command.Connection) : null;
        return SqlParameterBinder.Bind(command, result.Parameters, dialect, strategy);
    }

    // ── DbConnection Direct Execution Overloads ────────────────────────────────

    public static int ExecuteNonQuery(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction = null,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        using (command)
        {
            int affected = command.ExecuteNonQuery();
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
            return affected;
        }
    }

    public static async Task<int> ExecuteNonQueryAsync(
        this DbConnection connection, 
        SqlQueryResult result, 
        DbTransaction? transaction = null, 
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        await using (command.ConfigureAwait(false))
        {
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
            return affected;
        }
    }

    public static object? ExecuteScalar(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction = null,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        using (command)
        {
            var value = command.ExecuteScalar();
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
            return value;
        }
    }

    public static async Task<object?> ExecuteScalarAsync(
        this DbConnection connection, 
        SqlQueryResult result, 
        DbTransaction? transaction = null, 
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        await using (command.ConfigureAwait(false))
        {
            var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
            return value;
        }
    }

    public static DbDataReader ExecuteReader(
        this DbConnection connection, 
        SqlQueryResult result, 
        CommandBehavior behavior = CommandBehavior.Default, 
        DbTransaction? transaction = null,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        var reader = command.ExecuteReader(behavior);
        return hasOutputs
            ? new OutputAwareDbDataReader(reader, command, result.Parameters, startIndex, ownsCommand: true)
            : reader;
    }

    public static async Task<DbDataReader> ExecuteReaderAsync(
        this DbConnection connection, 
        SqlQueryResult result, 
        CommandBehavior behavior = CommandBehavior.Default, 
        DbTransaction? transaction = null, 
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs) = connection.CreateBoundCommand(result, transaction, strategy);
        var reader = await command.ExecuteReaderAsync(behavior, cancellationToken).ConfigureAwait(false);
        return hasOutputs
            ? new OutputAwareDbDataReader(reader, command, result.Parameters, startIndex, ownsCommand: true)
            : reader;
    }

    // ── DbCommand Execution Overloads ──────────────────────────────────────────

    public static int ExecuteNonQuery(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs) = command.ApplyResult(result, strategy);
        int affected = command.ExecuteNonQuery();
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
        return affected;
    }

    public static async Task<int> ExecuteNonQueryAsync(
        this DbCommand command,
        SqlQueryResult result,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs) = command.ApplyResult(result, strategy);
        int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
        return affected;
    }

    public static object? ExecuteScalar(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs) = command.ApplyResult(result, strategy);
        var value = command.ExecuteScalar();
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
        return value;
    }

    public static async Task<object?> ExecuteScalarAsync(
        this DbCommand command,
        SqlQueryResult result,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs) = command.ApplyResult(result, strategy);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex);
        return value;
    }

    // ── Private Helpers ────────────────────────────────────────────────────────

    private static (DbCommand Command, int BindStartIndex, bool HasOutputs) CreateBoundCommand(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction,
        IParameterBinderStrategy? strategy)
    {
        var command = connection.CreateCommand();
        if (transaction != null) command.Transaction = transaction;
        var (startIndex, hasOutputs) = command.ApplyResult(result, strategy);
        return (command, startIndex, hasOutputs);
    }

    private static (int BindStartIndex, bool HasOutputs) ApplyResult(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy)
    {
        command.CommandText = result.Sql;
        return command.BindParameters(result, strategy: strategy);
    }

    // ── Dialect Detection Private Helpers ──────────────────────────────────────

    private static ISqlDialect DetectDialect(IDbConnection connection)
    {
        var type = connection.GetType();
        var currentType = type;

        while (currentType != null && currentType != typeof(object))
        {
            foreach (var resolver in ConnectionResolvers)
            {
                if (resolver(currentType) is ISqlDialect customDialect) return customDialect;
            }
            currentType = currentType.BaseType;
        }

        var dialect = TryMatchConnectionHierarchy(connection);

        return dialect ?? throw new NotSupportedException(
            $"The connection type '{type.Name}' is not automatically mapped to a known SQL dialect. " +
            "Instantiate SqlBuilder manually and provide a custom ISqlDialect, or register a resolver via SqlInterpolAdoNetExtensions.ConnectionResolvers.");
    }

    private static ISqlDialect? TryMatchConnectionHierarchy(IDbConnection connection)
    {
        var type = connection.GetType();
        while (type != null && type != typeof(object))
        {
            var dialect = TryMatchConnectionType(type);
            if (dialect != null) return dialect;
            type = type.BaseType;
        }
        return null;
    }

    private static ISqlDialect? TryMatchConnectionType(Type type) => type.Name switch
    {
        "SqlConnection" when type.Namespace is "Microsoft.Data.SqlClient" or "System.Data.SqlClient"
            => new SqlServerDialect(),
        "NpgsqlConnection"  => new PostgreSqlDialect(),
        "SqliteConnection"  => new SqLiteDialect(),
        "MySqlConnection"   => new MySqlDialect(),
        "OracleConnection"  => new OracleDialect(),
        "FbConnection"      => new FirebirdDialect(),
        _                   => null
    };
}

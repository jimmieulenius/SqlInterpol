using System.Data;
using System.Data.Common;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Infrastructure;

namespace SqlInterpol.AdoNet;

public static class SqlInterpolAdoNetExtensions
{
    private static readonly ThreadSafeResolverList<Func<Type, ISqlDialect?>> _connectionResolvers = new();
    private static readonly ThreadSafeResolverList<Func<Type, IParameterBinderStrategy?>> _binderStrategyResolvers = new();

    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers => _connectionResolvers;

    internal static Func<Type, ISqlDialect?>[] ConnectionResolversSnapshot => _connectionResolvers.Snapshot;

    /// <summary>
    /// Optional provider strategy resolvers keyed by <see cref="DbCommand"/> runtime type
    /// (e.g. registering a provider-specific binding strategy for a custom <see cref="DbCommand"/> subclass).
    /// </summary>
    public static IList<Func<Type, IParameterBinderStrategy?>> BinderStrategyResolvers => _binderStrategyResolvers;

    /// <summary>
    /// Resolves a registered <see cref="IParameterBinderStrategy"/> matching <paramref name="command"/>'s type hierarchy,
    /// or <see langword="null"/> if none is registered.
    /// </summary>
    public static IParameterBinderStrategy? ResolveBinderStrategy(DbCommand command)
    {
        var snapshot = _binderStrategyResolvers.Snapshot;
        if (snapshot.Length == 0) return null;

        var type = command.GetType();
        while (type != null && type != typeof(object))
        {
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i](type) is IParameterBinderStrategy resolved)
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
        dialect ??= command.Connection is not null ? SqlDialectFactory.TryResolveConnection(command.Connection) : null;
        return SqlParameterBinder.Bind(command, result.Parameters, dialect, strategy);
    }

    // ── DbConnection Direct Execution Overloads ────────────────────────────────

    public static int ExecuteNonQuery(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction = null,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        using (command)
        {
            int affected = command.ExecuteNonQuery();
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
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
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        await using (command.ConfigureAwait(false))
        {
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
            return affected;
        }
    }

    public static object? ExecuteScalar(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction = null,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        using (command)
        {
            var value = command.ExecuteScalar();
            if (hasOutputs)
            {
                SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
                if (value is null or DBNull && TryGetFirstSourceColumnOutputValue(command, result.Parameters, startIndex, effectiveStrategy, out var synth))
                    return synth;
            }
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
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        await using (command.ConfigureAwait(false))
        {
            var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (hasOutputs)
            {
                SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
                if (value is null or DBNull && TryGetFirstSourceColumnOutputValue(command, result.Parameters, startIndex, effectiveStrategy, out var synth))
                    return synth;
            }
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
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        bool hasSynthOutputs = hasOutputs && HasSourceColumnOutputs(result.Parameters);
        bool closeConn = (behavior & CommandBehavior.CloseConnection) != 0;
        var innerBehavior = hasSynthOutputs ? (behavior & ~CommandBehavior.CloseConnection) : behavior;

        var reader = command.ExecuteReader(innerBehavior);
        if (!hasOutputs) return reader;

        if (hasSynthOutputs && reader.FieldCount == 0)
        {
            int recordsAffected = reader.RecordsAffected;
            reader.Dispose();
            SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
            var synthReader = SynthesizedOutputDbDataReader.Create(
                command, result.Parameters, startIndex, recordsAffected, effectiveStrategy, closeConn ? connection : null);
            command.Dispose();
            return synthReader;
        }

        return new OutputAwareDbDataReader(reader, command, result.Parameters, startIndex, ownsCommand: true, effectiveStrategy);
    }

    public static async Task<DbDataReader> ExecuteReaderAsync(
        this DbConnection connection,
        SqlQueryResult result,
        CommandBehavior behavior = CommandBehavior.Default,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (command, startIndex, hasOutputs, effectiveStrategy) = connection.CreateBoundCommand(result, transaction, strategy);
        bool hasSynthOutputs = hasOutputs && HasSourceColumnOutputs(result.Parameters);
        bool closeConn = (behavior & CommandBehavior.CloseConnection) != 0;
        var innerBehavior = hasSynthOutputs ? (behavior & ~CommandBehavior.CloseConnection) : behavior;

        var reader = await command.ExecuteReaderAsync(innerBehavior, cancellationToken).ConfigureAwait(false);
        if (!hasOutputs) return reader;

        if (hasSynthOutputs && reader.FieldCount == 0)
        {
            int recordsAffected = reader.RecordsAffected;
            await reader.DisposeAsync().ConfigureAwait(false);
            SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
            var synthReader = SynthesizedOutputDbDataReader.Create(
                command, result.Parameters, startIndex, recordsAffected, effectiveStrategy, closeConn ? connection : null);
            await command.DisposeAsync().ConfigureAwait(false);
            return synthReader;
        }

        return new OutputAwareDbDataReader(reader, command, result.Parameters, startIndex, ownsCommand: true, effectiveStrategy);
    }

    // ── DbCommand Execution Overloads ──────────────────────────────────────────

    public static int ExecuteNonQuery(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs, effectiveStrategy) = command.ApplyResult(result, strategy);
        int affected = command.ExecuteNonQuery();
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
        return affected;
    }

    public static async Task<int> ExecuteNonQueryAsync(
        this DbCommand command,
        SqlQueryResult result,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs, effectiveStrategy) = command.ApplyResult(result, strategy);
        int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (hasOutputs) SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
        return affected;
    }

    public static object? ExecuteScalar(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs, effectiveStrategy) = command.ApplyResult(result, strategy);
        var value = command.ExecuteScalar();
        if (hasOutputs)
        {
            SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
            if (value is null or DBNull && TryGetFirstSourceColumnOutputValue(command, result.Parameters, startIndex, effectiveStrategy, out var synth))
                return synth;
        }
        return value;
    }

    public static async Task<object?> ExecuteScalarAsync(
        this DbCommand command,
        SqlQueryResult result,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (startIndex, hasOutputs, effectiveStrategy) = command.ApplyResult(result, strategy);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (hasOutputs)
        {
            SqlParameterBinder.ReadOutputParameters(command, result.Parameters, startIndex, effectiveStrategy);
            if (value is null or DBNull && TryGetFirstSourceColumnOutputValue(command, result.Parameters, startIndex, effectiveStrategy, out var synth))
                return synth;
        }
        return value;
    }

    // ── Private Helpers ────────────────────────────────────────────────────────

    private static (DbCommand Command, int BindStartIndex, bool HasOutputs, IParameterBinderStrategy? Strategy) CreateBoundCommand(
        this DbConnection connection,
        SqlQueryResult result,
        DbTransaction? transaction,
        IParameterBinderStrategy? strategy)
    {
        var command = connection.CreateCommand();
        if (transaction != null) command.Transaction = transaction;
        var (startIndex, hasOutputs, effectiveStrategy) = command.ApplyResult(result, strategy);
        return (command, startIndex, hasOutputs, effectiveStrategy);
    }

    private static (int BindStartIndex, bool HasOutputs, IParameterBinderStrategy? Strategy) ApplyResult(
        this DbCommand command,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy)
    {
        command.CommandText = result.Sql;
        var effectiveStrategy = strategy ?? ResolveBinderStrategy(command);
        var (startIndex, hasOutputs) = command.BindParameters(result, strategy: effectiveStrategy);
        return (startIndex, hasOutputs, effectiveStrategy);
    }

    private static bool HasSourceColumnOutputs(SqlQueryParameterCollection parameters)
    {
        var span = parameters.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i].IsOutput && span[i].SourceColumn is not null)
                return true;
        }
        return false;
    }

    private static bool TryGetFirstSourceColumnOutputValue(
        DbCommand command,
        SqlQueryParameterCollection parameters,
        int bindStartIndex,
        IParameterBinderStrategy? strategy,
        out object? value)
    {
        var span = parameters.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i].IsOutput && span[i].SourceColumn is not null)
            {
                var raw = command.Parameters[bindStartIndex + i].Value;
                if (strategy is not null)
                    raw = strategy.NormalizeOutputValue(raw);
                value = raw is DBNull ? null : raw;
                return true;
            }
        }
        value = null;
        return false;
    }

    // ── Dialect Detection Private Helpers (Delegated to SqlDialectFactory) ─────

    private static ISqlDialect DetectDialect(IDbConnection connection) =>
        SqlDialectFactory.TryResolveConnection(connection)
        ?? throw new NotSupportedException(
            $"The connection type '{connection.GetType().Name}' is not automatically mapped to a known SQL dialect. " +
            "Instantiate SqlBuilder manually and provide a custom ISqlDialect, or register a resolver via SqlDialectFactory.ConnectionResolvers.");
}

using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SqlInterpol.AdoNet;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Schema;

namespace SqlInterpol.EFCore;

/// <summary>
/// Extension methods that bridge <see cref="SqlBuilder"/> with Entity Framework Core's
/// <see cref="DbContext"/>, enabling dialect auto-detection, parameter materialization,
/// and entity-to-table mapping without hardcoding provider-specific types.
/// </summary>
public static class SqlInterpolEFCoreExtensions
{
    /// <summary>
    /// Resolvers for mapping EF Core provider names to a SQL dialect.
    /// Backed by <see cref="SqlDialectFactory.ProviderResolvers"/>.
    /// </summary>
    public static IList<Func<string, ISqlDialect?>> ProviderResolvers => SqlDialectFactory.ProviderResolvers;

    /// <summary>
    /// Resolvers for mapping <see cref="DbConnection"/> types to a SQL dialect.
    /// Backed by <see cref="SqlDialectFactory.ConnectionResolvers"/> so registrations are shared across Dapper and EF Core.
    /// </summary>
    public static IList<Func<Type, ISqlDialect?>> ConnectionResolvers => SqlDialectFactory.ConnectionResolvers;

    /// <summary>
    /// Creates a <see cref="SqlBuilder"/> whose dialect is automatically resolved from
    /// the EF Core provider configured on <paramref name="context"/>.
    /// </summary>
    public static SqlBuilder CreateSqlBuilder(this DbContext context, SqlInterpolOptions? options = null)
    {
        var providerName = context.Database.ProviderName;

        var dialect = SqlDialectFactory.TryResolveProvider(providerName)
            ?? (context.Database.IsRelational()
                ? SqlDialectFactory.TryResolveConnection(context.Database.GetDbConnection())
                : null)
            ?? throw new NotSupportedException(
                $"The EF Core provider '{providerName}' is not automatically mapped to a known SQL dialect. " +
                "Instantiate SqlBuilder manually and provide a custom ISqlDialect, or register a resolver via SqlDialectFactory.ProviderResolvers.");

        return new SqlBuilder(dialect, options);
    }

    /// <summary>
    /// Materializes all parameters from a <see cref="SqlQueryResult"/> into an array of
    /// provider-native <see cref="DbParameter"/> instances with full direction, size, precision,
    /// scale, and gated <see cref="System.Data.DbType"/> fidelity.
    /// </summary>
    public static DbParameter[] ToDbParameters(
        this SqlQueryResult result,
        DbContext context,
        IParameterBinderStrategy? strategy = null)
    {
        var span = result.Parameters.AsSpan();
        if (span.Length == 0)
            return [];

        var connection = context.Database.GetDbConnection();
        using var command = connection.CreateCommand();

        strategy ??= SqlInterpolAdoNetExtensions.ResolveBinderStrategy(command);
        var dialect = SqlDialectFactory.TryResolveProvider(context.Database.ProviderName)
            ?? SqlDialectFactory.TryResolveConnection(connection);

        var parameters = new DbParameter[span.Length];
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            parameters[i] = SqlParameterBinder.CreateParameter(command, in p, dialect, strategy);
        }

        return parameters;
    }

    /// <summary>
    /// Returns an <see cref="IQueryable{TEntity}"/> by forwarding <paramref name="result"/>
    /// to <c>FromSqlRaw</c> with all parameters materialized into provider-native
    /// <see cref="DbParameter"/> instances.
    /// </summary>
    public static IQueryable<TEntity> FromSql<TEntity>(this DbContext context, SqlQueryResult result)
        where TEntity : class
        => context.Set<TEntity>().FromSqlRaw(result.Sql, result.ToDbParameters(context));

    /// <summary>
    /// Returns an <see cref="IQueryable{TResult}"/> for an unmapped DTO, record, or scalar type
    /// by forwarding <paramref name="result"/> to <c>SqlQueryRaw</c> with all parameters materialized
    /// into provider-native <see cref="DbParameter"/> instances.
    /// </summary>
    public static IQueryable<TResult> SqlQuery<TResult>(this DbContext context, SqlQueryResult result)
        => context.Database.SqlQueryRaw<TResult>(result.Sql, result.ToDbParameters(context));

    /// <summary>
    /// Executes a non-query SQL statement and returns the number of rows affected,
    /// populating any bound output parameter handles after execution.
    /// </summary>
    public static int ExecuteSql(
        this DbContext context,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy = null)
    {
        var (dbParams, effectiveStrategy) = MaterializeDbParameters(context, result, strategy);
        bool hasOutputs = dbParams.Length > 0 && SqlParameterBinder.HasOutputParameters(result.Parameters);
        bool manageConnection = hasOutputs
            && context.Database.CurrentTransaction is null
            && context.Database.GetDbConnection().State != System.Data.ConnectionState.Open;

        if (manageConnection)
            context.Database.OpenConnection();

        try
        {
            int affected = context.Database.ExecuteSqlRaw(result.Sql, dbParams);
            if (hasOutputs)
                ReadOutputs(context, result, dbParams, effectiveStrategy);
            return affected;
        }
        finally
        {
            if (manageConnection)
                context.Database.CloseConnection();
        }
    }

    /// <summary>
    /// Asynchronously executes a non-query SQL statement and returns the number of rows affected,
    /// populating any bound output parameter handles after execution.
    /// </summary>
    public static Task<int> ExecuteSqlAsync(
        this DbContext context,
        SqlQueryResult result,
        CancellationToken cancellationToken = default,
        IParameterBinderStrategy? strategy = null)
    {
        var (dbParams, effectiveStrategy) = MaterializeDbParameters(context, result, strategy);
        if (dbParams.Length == 0 || !SqlParameterBinder.HasOutputParameters(result.Parameters))
            return context.Database.ExecuteSqlRawAsync(result.Sql, dbParams, cancellationToken);

        return ExecuteSqlWithOutputsAsync(context, result, dbParams, effectiveStrategy, cancellationToken);
    }

    private static (DbParameter[] Parameters, IParameterBinderStrategy? Strategy) MaterializeDbParameters(
        DbContext context,
        SqlQueryResult result,
        IParameterBinderStrategy? strategy)
    {
        var span = result.Parameters.AsSpan();
        if (span.Length == 0)
            return ([], strategy);

        var connection = context.Database.GetDbConnection();
        using var command = connection.CreateCommand();

        var effectiveStrategy = strategy ?? SqlInterpolAdoNetExtensions.ResolveBinderStrategy(command);
        var dialect = SqlDialectFactory.TryResolveProvider(context.Database.ProviderName)
            ?? SqlDialectFactory.TryResolveConnection(connection);

        var parameters = new DbParameter[span.Length];
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            parameters[i] = SqlParameterBinder.CreateParameter(command, in p, dialect, effectiveStrategy);
        }

        return (parameters, effectiveStrategy);
    }

    private static void ReadOutputs(
        DbContext context,
        SqlQueryResult result,
        DbParameter[] dbParams,
        IParameterBinderStrategy? strategy)
    {
        if (strategy is not null)
        {
            var connection = context.Database.GetDbConnection();
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction();
            strategy.PopulateOutputParameters(connection, transaction, System.Data.CommandType.Text, result.Parameters, dbParams);
        }

        SqlParameterBinder.ReadOutputParameters(result.Parameters, dbParams, strategy);
    }

    private static async Task<int> ExecuteSqlWithOutputsAsync(
        DbContext context,
        SqlQueryResult result,
        DbParameter[] dbParams,
        IParameterBinderStrategy? strategy,
        CancellationToken cancellationToken)
    {
        bool manageConnection = context.Database.CurrentTransaction is null
            && context.Database.GetDbConnection().State != System.Data.ConnectionState.Open;

        if (manageConnection)
            await context.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            int affected = await context.Database.ExecuteSqlRawAsync(result.Sql, dbParams, cancellationToken).ConfigureAwait(false);
            ReadOutputs(context, result, dbParams, strategy);
            return affected;
        }
        finally
        {
            if (manageConnection)
                await context.Database.CloseConnectionAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Configures an EF Core entity mapping from <see cref="SqlMetadataRegistry"/> metadata,
    /// including table/view routing, column name overrides, and enum format conversions.
    /// </summary>
    [RequiresDynamicCode("EF Core model building uses reflection internally. This method is not compatible with Native AOT.")]
    [RequiresUnreferencedCode("Column metadata is resolved via SqlMetadataRegistry which accesses member metadata that may be trimmed in Native AOT.")]
    public static ModelBuilder MapSqlEntity<T>(this ModelBuilder modelBuilder, SqlInterpolOptions? options = null)
        where T : class
    {
        var metadata = SqlMetadataRegistry.GetMetadata<T>();
        options ??= SqlInterpolOptions.DefaultFactory?.Invoke() ?? new SqlInterpolOptions();

        var entityBuilder = modelBuilder.Entity<T>();
        var schema = string.IsNullOrWhiteSpace(metadata.Schema) ? null : metadata.Schema;

        if (metadata.Type == SqlEntityType.View)
            entityBuilder.ToView(metadata.Name, schema);
        else
            entityBuilder.ToTable(metadata.Name, schema);

        foreach (var (propertyInfo, columnName) in metadata.Columns)
        {
            var propertyBuilder = entityBuilder
                .Property(propertyInfo.Name)
                .HasColumnName(columnName);

            var underlyingType = Nullable.GetUnderlyingType(propertyInfo.PropertyType) ?? propertyInfo.PropertyType;

            if (underlyingType.IsEnum)
            {
                var enumAttribute = propertyInfo.GetCustomAttribute<SqlEnumFormatAttribute>();
                var format = enumAttribute?.Format ?? options.EnumFormat;

                if (format == SqlEnumFormat.String)
                    propertyBuilder.HasConversion<string>();
            }
        }

        return modelBuilder;
    }
}

using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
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
    /// <param name="context">The active <see cref="DbContext"/> whose provider is inspected.</param>
    /// <param name="options">Optional interpolation configuration; uses defaults when <see langword="null"/>.</param>
    /// <returns>A <see cref="SqlBuilder"/> pre-configured with the detected SQL dialect.</returns>
    /// <exception cref="NotSupportedException">
    /// Thrown when the provider cannot be mapped to a known dialect.
    /// Instantiate <see cref="SqlBuilder"/> manually with a custom <see cref="ISqlDialect"/> in that case.
    /// </exception>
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
    /// provider-native <see cref="DbParameter"/> instances by delegating creation to the
    /// connection's own <see cref="DbCommand.CreateParameter"/> factory. This guarantees
    /// the correct concrete type (e.g. <c>NpgsqlParameter</c>) without hardcoding any
    /// provider dependency.
    /// </summary>
    /// <param name="result">The query result whose <see cref="SqlQueryResult.Parameters"/> are materialized.</param>
    /// <param name="context">The active <see cref="DbContext"/> whose connection factory is used.</param>
    /// <returns>An array of <see cref="DbParameter"/> instances ready for command execution.</returns>
    public static DbParameter[] ToDbParameters(this SqlQueryResult result, DbContext context)
    {
        if (result.Parameters.Count == 0)
            return [];

        // Spawning parameters from the live connection guarantees the correct concrete type
        // (e.g. SqliteParameter vs NpgsqlParameter) without hardcoding any provider dependency.
        using var command = context.Database.GetDbConnection().CreateCommand();

        var parameters = new DbParameter[result.Parameters.Count];
        int index = 0;

        foreach (var kvp in result.Parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = kvp.Key;
            parameter.Value = kvp.Value ?? DBNull.Value;
            parameters[index++] = parameter;
        }

        return parameters;
    }

    /// <summary>
    /// Returns an <see cref="IQueryable{TEntity}"/> by forwarding <paramref name="result"/>
    /// to <c>FromSqlRaw</c> with all parameters materialized into provider-native
    /// <see cref="DbParameter"/> instances.
    /// </summary>
    /// <typeparam name="TEntity">The EF Core entity type to query.</typeparam>
    /// <param name="context">The active <see cref="DbContext"/>.</param>
    /// <param name="result">The SQL query and its bound parameters.</param>
    /// <returns>A composable <see cref="IQueryable{TEntity}"/>.</returns>
    public static IQueryable<TEntity> FromSql<TEntity>(this DbContext context, SqlQueryResult result)
        where TEntity : class
        => context.Set<TEntity>().FromSqlRaw(result.Sql, result.ToDbParameters(context));

    /// <summary>
    /// Returns an <see cref="IQueryable{TResult}"/> for an unmapped DTO, record, or scalar type
    /// by forwarding <paramref name="result"/> to <c>SqlQueryRaw</c> with all parameters materialized
    /// into provider-native <see cref="DbParameter"/> instances.
    /// </summary>
    /// <typeparam name="TResult">The unmapped projection or scalar type to query.</typeparam>
    /// <param name="context">The active <see cref="DbContext"/>.</param>
    /// <param name="result">The SQL query and its bound parameters.</param>
    /// <returns>A composable <see cref="IQueryable{TResult}"/>.</returns>
    public static IQueryable<TResult> SqlQuery<TResult>(this DbContext context, SqlQueryResult result)
        => context.Database.SqlQueryRaw<TResult>(result.Sql, result.ToDbParameters(context));

    /// <summary>
    /// Executes a non-query SQL statement and returns the number of rows affected.
    /// </summary>
    /// <param name="context">The active <see cref="DbContext"/>.</param>
    /// <param name="result">The SQL statement and its bound parameters.</param>
    /// <returns>The number of state entries written to the database.</returns>
    public static int ExecuteSql(this DbContext context, SqlQueryResult result)
        => context.Database.ExecuteSqlRaw(result.Sql, result.ToDbParameters(context));

    /// <summary>
    /// Asynchronously executes a non-query SQL statement and returns the number of rows affected.
    /// </summary>
    /// <param name="context">The active <see cref="DbContext"/>.</param>
    /// <param name="result">The SQL statement and its bound parameters.</param>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> representing the asynchronous operation,
    /// containing the number of rows affected.
    /// </returns>
    public static Task<int> ExecuteSqlAsync(
        this DbContext context,
        SqlQueryResult result,
        CancellationToken cancellationToken = default)
        => context.Database.ExecuteSqlRawAsync(result.Sql, result.ToDbParameters(context), cancellationToken);

    /// <summary>
    /// Configures an EF Core entity mapping from <see cref="SqlMetadataRegistry"/> metadata,
    /// including table/view routing, column name overrides, and enum format conversions.
    /// </summary>
    /// <remarks>
    /// Column metadata is resolved via <see cref="SqlMetadataRegistry.GetMetadata{T}"/>, which
    /// uses reflection internally. This method is safe for JIT but is not compatible with
    /// Native AOT or full IL trimming, as both EF Core model building and the metadata registry
    /// rely on runtime reflection.
    /// </remarks>
    /// <typeparam name="T">The entity class to configure.</typeparam>
    /// <param name="modelBuilder">The EF Core <see cref="ModelBuilder"/> to configure.</param>
    /// <param name="options">
    /// Optional interpolation options that control global defaults such as enum formatting.
    /// Uses <see cref="SqlInterpolOptions.DefaultFactory"/> when <see langword="null"/>.
    /// </param>
    /// <returns>The same <see cref="ModelBuilder"/> for fluent chaining.</returns>
    [RequiresDynamicCode("EF Core model building uses reflection internally. This method is not compatible with Native AOT.")]
    [RequiresUnreferencedCode("Column metadata is resolved via SqlMetadataRegistry which accesses member metadata that may be trimmed in Native AOT.")]
    public static ModelBuilder MapSqlEntity<T>(this ModelBuilder modelBuilder, SqlInterpolOptions? options = null)
        where T : class
    {
        var metadata = SqlMetadataRegistry.GetMetadata<T>();
        options ??= SqlInterpolOptions.DefaultFactory?.Invoke() ?? new SqlInterpolOptions();

        var entityBuilder = modelBuilder.Entity<T>();
        var schema = string.IsNullOrWhiteSpace(metadata.Schema) ? null : metadata.Schema;

        // Respect [SqlView] vs [SqlTable] — views must not be treated as tables by EF Core migrations.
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
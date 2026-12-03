using System.Data;
using System.Data.Common;
using SqlInterpol.Dialects;

namespace SqlInterpol.AdoNet;

/// <summary>
/// High-performance ADO.NET parameter binder and output readback helper using
/// bounds-check-eliminated <see cref="ReadOnlySpan{T}"/> iteration.
/// </summary>
public static class SqlParameterBinder
{
    /// <summary>
    /// Returns <see langword="true"/> if any parameter in <paramref name="collection"/>
    /// has a non-input direction (<see cref="ParameterDirection.Output"/>,
    /// <see cref="ParameterDirection.InputOutput"/>, or <see cref="ParameterDirection.ReturnValue"/>).
    /// </summary>
    public static bool HasOutputParameters(SqlQueryParameterCollection collection)
    {
        var span = collection.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i].IsOutput) return true;
        }
        return false;
    }

    /// <summary>
    /// Resolves the <see cref="DbType"/> to assign for <paramref name="parameter"/>.
    /// Returns explicit overrides as-is, infers <see cref="DbType"/> only for <see langword="null"/> inputs
    /// and output parameters, and returns <see langword="null"/> for standard non-null inputs so the
    /// ADO.NET provider can use its native type mapping (e.g. Npgsql <see cref="DateTimeKind.Utc"/>).
    /// </summary>
    public static DbType? ResolveDbType(in SqlQueryParameter parameter, IParameterBinderStrategy? strategy = null)
    {
        if (parameter.DbType.HasValue)
        {
            return parameter.DbType.Value;
        }

        if (!parameter.IsOutput && parameter.Value is not null)
        {
            return null;
        }

        if (strategy?.ShouldSuppressDbType(parameter.ClrType) == true)
        {
            return null;
        }

        var underlying = Nullable.GetUnderlyingType(parameter.ClrType) ?? parameter.ClrType;
        return SqlDbTypeMap.FromType(underlying);
    }

    /// <summary>
    /// Creates and configures a single provider-native <see cref="DbParameter"/> from <paramref name="parameter"/>.
    /// </summary>
    public static DbParameter CreateParameter(
        DbCommand command,
        in SqlQueryParameter parameter,
        ISqlDialect? dialect = null,
        IParameterBinderStrategy? strategy = null)
    {
        if (parameter.IsOutput && dialect is not null)
        {
            ValidateOutputParameter(in parameter, dialect);
        }

        var dbParam = command.CreateParameter();
        dbParam.ParameterName = strategy?.GetParameterName(parameter.Name) ?? parameter.Name;
        dbParam.Value = parameter.Value ?? DBNull.Value;
        dbParam.Direction = parameter.Direction;

        var dbType = ResolveDbType(in parameter, strategy);
        if (dbType.HasValue)
        {
            dbParam.DbType = dbType.Value;
        }

        if (parameter.Size.HasValue) dbParam.Size = parameter.Size.Value;
        if (parameter.Precision.HasValue) ((IDbDataParameter)dbParam).Precision = parameter.Precision.Value;
        if (parameter.Scale.HasValue) ((IDbDataParameter)dbParam).Scale = parameter.Scale.Value;

        return dbParam;
    }

    /// <summary>
    /// Binds all parameters from <paramref name="collection"/> onto <paramref name="command"/>.
    /// </summary>
    /// <param name="command">The target ADO.NET command.</param>
    /// <param name="collection">The compiled parameters to bind.</param>
    /// <param name="dialect">Optional active dialect for provider-specific output validation.</param>
    /// <param name="strategy">Optional provider binding strategy (e.g. Oracle ODP.NET).</param>
    /// <returns>
    /// The starting index inside <see cref="DbCommand.Parameters"/> where binding began,
    /// and a flag indicating whether at least one parameter has an output direction.
    /// </returns>
    public static (int BindStartIndex, bool HasOutputParams) Bind(
        DbCommand command,
        SqlQueryParameterCollection collection,
        ISqlDialect? dialect = null,
        IParameterBinderStrategy? strategy = null)
    {
        strategy?.ConfigureCommand(command);

        int startIndex = command.Parameters.Count;
        bool hasOutputs = false;
        var span = collection.AsSpan();

        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            var dbParam = CreateParameter(command, in p, dialect, strategy);
            command.Parameters.Add(dbParam);
            if (p.IsOutput) hasOutputs = true;
        }

        return (startIndex, hasOutputs);
    }

    /// <summary>
    /// Copies database-returned output parameter values back into their bound output handles using
    /// O(1) positional lookup, immune to provider-specific parameter name prefix differences.
    /// </summary>
    public static void ReadOutputParameters(
        DbCommand command,
        SqlQueryParameterCollection collection,
        int bindStartIndex,
        IParameterBinderStrategy? strategy = null)
    {
        strategy ??= SqlInterpolAdoNetExtensions.ResolveBinderStrategy(command);
        var span = collection.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            if (p.IsOutput)
            {
                var raw = command.Parameters[bindStartIndex + i].Value;
                if (strategy is not null) raw = strategy.NormalizeOutputValue(raw);
                p.SetOutputValue(raw);
            }
        }
    }

    /// <summary>
    /// Copies database-returned output parameter values from an already-materialized <see cref="DbParameter"/> array.
    /// </summary>
    public static void ReadOutputParameters(
        SqlQueryParameterCollection collection,
        DbParameter[] dbParameters)
    {
        var span = collection.AsSpan();
        for (int i = 0; i < span.Length && i < dbParameters.Length; i++)
        {
            ref readonly var p = ref span[i];
            if (p.IsOutput)
            {
                p.SetOutputValue(dbParameters[i].Value);
            }
        }
    }

    private static void ValidateOutputParameter(ref readonly SqlQueryParameter p, ISqlDialect dialect)
    {
        if (dialect.Kind != SqlDialectKind.SqlServer) return;

        var underlying = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
        if (underlying == typeof(decimal) && !p.Precision.HasValue)
        {
            throw new InvalidOperationException(
                $"Output parameter '{p.Name}' of type decimal requires explicit Precision and Scale. " +
                "SQL Server defaults to decimal(18,0) which silently truncates decimal places. " +
                "Use db.Out<decimal>(precision: 29, scale: 4) or appropriate values.");
        }

        if ((underlying == typeof(string) || underlying == typeof(byte[])) && !p.Size.HasValue)
        {
            throw new InvalidOperationException(
                $"Output parameter '{p.Name}' of type {underlying.Name} requires an explicit Size. " +
                "Use db.Out<string>(size: -1) for NVARCHAR(MAX) or a positive value.");
        }
    }
}

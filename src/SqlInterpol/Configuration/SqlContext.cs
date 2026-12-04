using System.Globalization;
using SqlInterpol.Dialects;
using SqlInterpol.Pipeline;

namespace SqlInterpol.Configuration;

/// <summary>
/// Default implementation of <see cref="ISqlContext"/>, holding the runtime state for a
/// <see cref="SqlBuilder"/> query build: dialect, renderer, options, and typed parameters.
/// </summary>
/// <param name="builder">The <see cref="SqlBuilder"/> that owns this context.</param>
/// <param name="dialect">The active SQL dialect.</param>
/// <param name="renderer">The renderer used to convert segments to SQL strings.</param>
/// <param name="options">The configuration options for this context.</param>
public class SqlContext(SqlBuilder builder, ISqlDialect dialect, ISqlSegmentRenderer renderer, SqlInterpolOptions? options = null)
    : ISqlContextInternal
{
    private List<SqlQueryParameter>? _params;

    /// <summary>Gets the <see cref="SqlBuilder"/> that owns this context.</summary>
    public SqlBuilder Builder { get; } = builder;

    /// <summary>Gets the active SQL dialect.</summary>
    public ISqlDialect Dialect { get; } = dialect;

    /// <summary>Gets the renderer used to convert segments to SQL strings.</summary>
    public ISqlSegmentRenderer Renderer { get; } = renderer;

    /// <summary>Gets the configuration options for this context.</summary>
    public SqlInterpolOptions Options { get; } = options ?? SqlInterpolOptions.GetOptions(dialect);

    /// <inheritdoc />
    public int ParameterCount => _params?.Count ?? 0;

    /// <inheritdoc />
    public string AddParameter<T>(T value) => CoreAddParameter(value, null);

    /// <inheritdoc />
    public string AddParameter(object? value, Type clrType) => CoreAddParameter(value, clrType, null);

    string ISqlContextInternal.AddParameter<T>(T value, SqlQueryParameterMetadata? metadata) =>
        CoreAddParameter(value, metadata);

    string ISqlContextInternal.AddParameter(object? value, Type clrType, SqlQueryParameterMetadata? metadata) =>
        CoreAddParameter(value, clrType, metadata);

    /// <inheritdoc />
    public SqlQueryParameterCollection GetParameters() =>
        _params is not { Count: > 0 }
            ? SqlQueryParameterCollection.Empty
            : new SqlQueryParameterCollection(_params.ToArray());

    /// <inheritdoc />
    public void Reset()
    {
        _params?.Clear();
    }

    private string CoreAddParameter<T>(T value, SqlQueryParameterMetadata? metadata)
    {
        CheckParameterLimit();
        int index = Options.Value.ParameterIndexStart + (_params?.Count ?? 0);
        string name = GetParameterName(index);

        var (resolvedValue, resolvedClrType) = ResolveEnumValue(value);
        (_params ??= new(4)).Add(new SqlQueryParameter(name, resolvedValue, resolvedClrType, metadata));
        return name;
    }

    private string CoreAddParameter(object? value, Type clrType, SqlQueryParameterMetadata? metadata)
    {
        CheckParameterLimit();
        int index = Options.Value.ParameterIndexStart + (_params?.Count ?? 0);
        string name = GetParameterName(index);

        if (clrType == typeof(object) && value is Enum)
        {
            clrType = value.GetType();
        }

        if (clrType.IsValueType)
        {
            var effectiveEnumType = clrType.IsEnum
                ? clrType
                : clrType.IsGenericType && Nullable.GetUnderlyingType(clrType) is { IsEnum: true } underlyingEnum
                    ? underlyingEnum
                    : null;

            if (effectiveEnumType is not null)
            {
                if (Options.Value.EnumFormat == SqlEnumFormat.String)
                {
                    value = value?.ToString();
                    clrType = typeof(string);
                }
                else
                {
                    var underlyingType = Enum.GetUnderlyingType(effectiveEnumType);
                    value = value is not null
                        ? Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture)
                        : null;
                    clrType = underlyingType;
                }
            }
        }

        (_params ??= new(4)).Add(new SqlQueryParameter(name, value, clrType, metadata));
        return name;
    }

    private (object? Value, Type ClrType) ResolveEnumValue<T>(T value)
    {
        var declaredType = typeof(T);
        var effectiveType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;

        if (!effectiveType.IsEnum)
        {
            return (value is null ? null : (object)value, declaredType);
        }

        if (Options.Value.EnumFormat == SqlEnumFormat.String)
        {
            return (value?.ToString(), typeof(string));
        }

        var underlyingType = Enum.GetUnderlyingType(effectiveType);
        return (
            value is not null ? Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture) : null,
            underlyingType);
    }

    private void CheckParameterLimit()
    {
        int maxParams = Options.QueryParametersMaxCount ?? Dialect.QueryParametersMaxCount;
        if ((_params?.Count ?? 0) >= maxParams)
        {
            throw new SqlParameterLimitException(maxParams, (_params?.Count ?? 0) + 1);
        }
    }

    private string GetParameterName(int index)
    {
        var prefixOverride = Options.ParameterPrefixOverride;
        if (prefixOverride is not null)
        {
            return string.Concat(prefixOverride, index.ToString(CultureInfo.InvariantCulture));
        }

        return Dialect.GetParameterName(index);
    }
}

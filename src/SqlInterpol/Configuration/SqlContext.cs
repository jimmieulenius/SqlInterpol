using System.Globalization;
using System.Runtime.CompilerServices;
using SqlInterpol.Dialects;
using SqlInterpol.Execution;
using SqlInterpol.Infrastructure;
using SqlInterpol.Pipeline;
using SqlInterpol.Segments;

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
    private static class ParameterTypeTraits<T>
    {
        public static readonly Type DeclaredType = typeof(T);
        public static readonly Type EffectiveType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        public static readonly bool IsEnum = EffectiveType.IsEnum;
        public static readonly Type? UnderlyingEnumType = IsEnum ? Enum.GetUnderlyingType(EffectiveType) : null;
    }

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

    bool ISqlContextInternal.TryGetParameter(string name, out SqlQueryParameter parameter)
    {
        if (_params is not null)
        {
            for (int i = _params.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_params[i].Name, name, StringComparison.Ordinal))
                {
                    parameter = _params[i];
                    return true;
                }
            }
        }

        parameter = default;
        return false;
    }

    /// <inheritdoc />
    public void Reset()
    {
        _params?.Clear();
    }

    internal void EnsureParameterCapacity(int additionalCount)
    {
        if (additionalCount <= 0) return;
        int maxParams = Options.QueryParametersMaxCount ?? Dialect.QueryParametersMaxCount;
        int target = Math.Min((_params?.Count ?? 0) + additionalCount, maxParams);
        if (_params is null)
        {
            _params = new List<SqlQueryParameter>(Math.Max(4, target));
        }
        else if (target > _params.Capacity)
        {
            _params.EnsureCapacity(target);
        }
    }

    internal static string ResolveCollectionSeparator(SqlInterpolOptions options)
    {
        var resolved = options.Value;
        string separator = resolved.CollectionSeparator;
        if (resolved.CollectionLayout == SqlCollectionLayout.Vertical)
        {
            return string.Concat(
                separator.TrimEnd(),
                Environment.NewLine,
                new string(' ', resolved.IndentSize));
        }
        return separator;
    }

    internal string AddPreboxedParameter<T>(object? boxedValue, SqlQueryParameterMetadata? metadata)
    {
        CheckParameterLimit();
        int index = (Options.ParameterIndexStart ?? 0) + (_params?.Count ?? 0);
        string name = GetParameterName(index);

        object? resolvedValue;
        Type resolvedClrType;

        if (!ParameterTypeTraits<T>.IsEnum)
        {
            resolvedValue = boxedValue;
            resolvedClrType = ParameterTypeTraits<T>.DeclaredType;
        }
        else if ((Options.EnumFormat ?? SqlEnumFormat.Integer) == SqlEnumFormat.String)
        {
            resolvedValue = boxedValue?.ToString();
            resolvedClrType = typeof(string);
        }
        else
        {
            var underlyingType = ParameterTypeTraits<T>.UnderlyingEnumType!;
            resolvedValue = boxedValue is not null
                ? Convert.ChangeType(boxedValue, underlyingType, CultureInfo.InvariantCulture)
                : null;
            resolvedClrType = underlyingType;
        }

        (_params ??= new(4)).Add(new SqlQueryParameter(name, resolvedValue, resolvedClrType, metadata));
        return name;
    }

    internal string AddScalarParametersAndJoin<TElement>(ReadOnlySpan<TElement> values)
    {
        int count = values.Length;
        int existingCount = _params?.Count ?? 0;
        int maxParams = Options.QueryParametersMaxCount ?? Dialect.QueryParametersMaxCount;

        string separator = ResolveCollectionSeparator(Options);
        var vsb = new ValueStringBuilder(stackalloc char[256]);
        try
        {
            if (existingCount + count > maxParams)
            {
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) vsb.Append(separator);
                    vsb.Append(CoreAddParameter(values[i], null));
                }
                return vsb.ToString();
            }

            var list = _params;
            if (list is null)
            {
                list = new List<SqlQueryParameter>(Math.Max(4, count));
                _params = list;
            }
            else if (existingCount + count > list.Capacity)
            {
                list.EnsureCapacity(existingCount + count);
            }

            int paramIndex = (Options.ParameterIndexStart ?? 0) + existingCount;
            string? prefixOverride = Options.ParameterPrefixOverride;
            string[]? nameCache = prefixOverride is null && Dialect is SqlDialectBase dialectBase
                ? dialectBase.GetOrCreateParameterNameCache()
                : null;

            bool isEnum = ParameterTypeTraits<TElement>.IsEnum;
            Type declaredType = ParameterTypeTraits<TElement>.DeclaredType;

            for (int i = 0; i < count; i++, paramIndex++)
            {
                string name = nameCache is not null && (uint)paramIndex < (uint)nameCache.Length
                    ? nameCache[paramIndex]
                    : GetParameterName(paramIndex);

                if (!isEnum)
                {
                    list.Add(new SqlQueryParameter(name, SqlBoxCache.Box(values[i]), declaredType, null));
                }
                else
                {
                    var (resolvedValue, resolvedClrType) = ResolveEnumValue(values[i]);
                    list.Add(new SqlQueryParameter(name, resolvedValue, resolvedClrType, null));
                }

                if (i > 0) vsb.Append(separator);
                vsb.Append(name);
            }

            return vsb.ToString();
        }
        finally
        {
            vsb.Dispose();
        }
    }

    private string CoreAddParameter<T>(T value, SqlQueryParameterMetadata? metadata)
    {
        CheckParameterLimit();
        int index = (Options.ParameterIndexStart ?? 0) + (_params?.Count ?? 0);
        string name = GetParameterName(index);

        var (resolvedValue, resolvedClrType) = ResolveEnumValue(value);
        (_params ??= new(4)).Add(new SqlQueryParameter(name, resolvedValue, resolvedClrType, metadata));
        return name;
    }

    private string CoreAddParameter(object? value, Type clrType, SqlQueryParameterMetadata? metadata)
    {
        CheckParameterLimit();
        int index = (Options.ParameterIndexStart ?? 0) + (_params?.Count ?? 0);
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
                if ((Options.EnumFormat ?? SqlEnumFormat.Integer) == SqlEnumFormat.String)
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private (object? Value, Type ClrType) ResolveEnumValue<T>(T value)
    {
        if (!ParameterTypeTraits<T>.IsEnum)
        {
            return (SqlBoxCache.Box(value), ParameterTypeTraits<T>.DeclaredType);
        }

        if ((Options.EnumFormat ?? SqlEnumFormat.Integer) == SqlEnumFormat.String)
        {
            return (value?.ToString(), typeof(string));
        }

        var underlyingType = ParameterTypeTraits<T>.UnderlyingEnumType!;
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

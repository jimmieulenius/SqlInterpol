using System.Globalization;

namespace SqlInterpol;

/// <summary>
/// Native AOT-safe converter for database output parameter values, handling types that
/// do not implement <see cref="IConvertible"/> such as <see cref="Guid"/>,
/// <see cref="DateTimeOffset"/>, <see cref="DateOnly"/>, <see cref="TimeOnly"/>,
/// <see cref="byte"/> arrays, and enums.
/// </summary>
internal static class SqlOutputConverter
{
    internal static T? ConvertFromDb<T>(object? raw)
    {
        // Guard null/DBNull before `raw is T` so T=object never leaks DBNull.Value.
        if (raw is null or DBNull) return default;

        if (raw is T direct) return direct;

        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        if (targetType == typeof(Guid))           return (T)(object)ParseGuid(raw);
        if (targetType == typeof(DateTimeOffset)) return (T)(object)ParseDateTimeOffset(raw);
        if (targetType == typeof(DateOnly))       return (T)(object)ParseDateOnly(raw);
        if (targetType == typeof(TimeOnly))       return (T)(object)ParseTimeOnly(raw);
        if (targetType.IsEnum)                    return (T)ParseEnum(targetType, raw);
        if (targetType == typeof(byte[]))         return raw is byte[] bytes
                                                      ? (T)(object)bytes
                                                      : throw new InvalidCastException($"Cannot convert '{raw.GetType().Name}' to byte[].");

        return (T)Convert.ChangeType(raw, targetType, CultureInfo.InvariantCulture);
    }

    private static Guid ParseGuid(object raw) =>
        raw is Guid g ? g
        : raw is byte[] bytes ? new Guid(bytes)
        : Guid.Parse(raw.ToString()!);

    private static DateTimeOffset ParseDateTimeOffset(object raw) =>
        raw is DateTimeOffset dto ? dto
        : raw is DateTime dt ? new DateTimeOffset(dt)
        : DateTimeOffset.Parse(raw.ToString()!, CultureInfo.InvariantCulture);

    private static DateOnly ParseDateOnly(object raw) =>
        raw is DateOnly d ? d
        : raw is DateTime dt ? DateOnly.FromDateTime(dt)
        : DateOnly.Parse(raw.ToString()!, CultureInfo.InvariantCulture);

    private static TimeOnly ParseTimeOnly(object raw) =>
        raw is TimeOnly t ? t
        : raw is TimeSpan ts ? TimeOnly.FromTimeSpan(ts)
        : TimeOnly.Parse(raw.ToString()!, CultureInfo.InvariantCulture);

    private static object ParseEnum(Type targetType, object raw)
    {
        if (raw is string s)
            return Enum.Parse(targetType, s, ignoreCase: true);

        var underlyingType = Enum.GetUnderlyingType(targetType);
        var converted = Convert.ChangeType(raw, underlyingType, CultureInfo.InvariantCulture);
        return Enum.ToObject(targetType, converted);
    }
}

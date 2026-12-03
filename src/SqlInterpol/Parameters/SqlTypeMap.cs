using System.Collections.Frozen;
using System.Data;

namespace SqlInterpol;

/// <summary>
/// AOT-safe, zero-allocation CLR-type to <see cref="DbType"/> cache resolved once per generic instantiation.
/// </summary>
internal static class SqlTypeMap<T>
{
    public static readonly DbType? Value = Compute();

    private static DbType? Compute()
    {
        var t = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        return SqlDbTypeMap.FromType(t);
    }
}

/// <summary>
/// Runtime <see cref="Type"/> to <see cref="DbType"/> lookup backed by a <see cref="FrozenDictionary{TKey, TValue}"/>.
/// </summary>
internal static class SqlDbTypeMap
{
    private static readonly FrozenDictionary<Type, DbType> _map = BuildMap();

    private static FrozenDictionary<Type, DbType> BuildMap() => new Dictionary<Type, DbType>
    {
        [typeof(bool)]           = DbType.Boolean,
        [typeof(byte)]           = DbType.Byte,
        [typeof(sbyte)]          = DbType.SByte,
        [typeof(short)]          = DbType.Int16,
        [typeof(ushort)]         = DbType.UInt16,
        [typeof(int)]            = DbType.Int32,
        [typeof(uint)]           = DbType.UInt32,
        [typeof(long)]           = DbType.Int64,
        [typeof(ulong)]          = DbType.UInt64,
        [typeof(float)]          = DbType.Single,
        [typeof(double)]         = DbType.Double,
        [typeof(decimal)]        = DbType.Decimal,
        [typeof(string)]         = DbType.String,
        [typeof(char)]           = DbType.StringFixedLength,
        [typeof(DateTime)]       = DbType.DateTime2,
        [typeof(DateTimeOffset)] = DbType.DateTimeOffset,
        [typeof(TimeSpan)]       = DbType.Time,
        [typeof(Guid)]           = DbType.Guid,
        [typeof(byte[])]         = DbType.Binary,
    }.ToFrozenDictionary();

    /// <summary>
    /// Returns the mapped <see cref="DbType"/> for <paramref name="type"/>, or <see langword="null"/>
    /// to defer type inference to the ADO.NET provider. Enum types are pre-converted before storage.
    /// </summary>
    public static DbType? FromType(Type type) =>
        _map.TryGetValue(type, out var dbType) ? dbType : null;
}

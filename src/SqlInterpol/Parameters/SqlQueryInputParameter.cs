using System.Data;

namespace SqlInterpol;

/// <summary>
/// Stack-only authoring wrapper for input parameters requiring explicit <see cref="System.Data.DbType"/>,
/// <see cref="Size"/>, <see cref="Precision"/>, or <see cref="Scale"/> overrides.
/// </summary>
/// <typeparam name="T">The declared CLR type of the parameter value.</typeparam>
/// <param name="value">The input value to bind.</param>
/// <param name="dbType">Optional explicit <see cref="System.Data.DbType"/> override.</param>
/// <param name="size">Optional explicit maximum size (in characters or bytes).</param>
/// <param name="precision">Optional numeric precision override.</param>
/// <param name="scale">Optional numeric scale override.</param>
public readonly struct SqlQueryInputParameter<T>(
    T? value,
    DbType? dbType = null,
    int? size = null,
    byte? precision = null,
    byte? scale = null)
{
    /// <summary>Gets the input value to bind.</summary>
    public T? Value { get; } = value;

    /// <summary>Gets the optional explicit <see cref="System.Data.DbType"/> override.</summary>
    public DbType? DbType { get; } = dbType;

    /// <summary>Gets the optional explicit parameter size.</summary>
    public int? Size { get; } = size;

    /// <summary>Gets the optional explicit numeric precision.</summary>
    public byte? Precision { get; } = precision;

    /// <summary>Gets the optional explicit numeric scale.</summary>
    public byte? Scale { get; } = scale;
}

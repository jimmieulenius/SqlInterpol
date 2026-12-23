using System.Data;

namespace SqlInterpol;

/// <summary>
/// An immutable, 32-byte compiled SQL parameter descriptor (4 managed references on 64-bit runtimes).
/// Cold-path metadata is stored in an optional sidecar that remains <see langword="null"/> for standard inputs.
/// </summary>
public readonly struct SqlQueryParameter
{
    private readonly SqlQueryParameterMetadata? _metadata;

    /// <summary>Gets the dialect-prefixed parameter name as it appears in the SQL text (e.g. <c>@p0</c>, <c>:p0</c>).</summary>
    public string Name { get; }

    /// <summary>
    /// Gets the parameter value, or <see langword="null"/> for null inputs.
    /// Conversion to <see cref="DBNull.Value"/> is performed by ADO.NET binders at bind time.
    /// </summary>
    public object? Value { get; }

    /// <summary>
    /// Gets the declared CLR type of the parameter, preserved even when <see cref="Value"/> is <see langword="null"/>.
    /// For enum parameters, this reflects the resolved wire type (<see cref="string"/> or the enum's underlying integer type).
    /// </summary>
    public Type ClrType { get; }

    /// <summary>Gets the parameter direction (defaults to <see cref="ParameterDirection.Input"/>).</summary>
    public ParameterDirection Direction => _metadata?.Direction ?? ParameterDirection.Input;

    /// <summary>Gets the optional explicit <see cref="System.Data.DbType"/> override.</summary>
    public DbType? DbType => _metadata?.DbType;

    /// <summary>Gets the optional explicit parameter size.</summary>
    public int? Size => _metadata?.Size;

    /// <summary>Gets the optional explicit numeric precision.</summary>
    public byte? Precision => _metadata?.Precision;

    /// <summary>Gets the optional explicit numeric scale.</summary>
    public byte? Scale => _metadata?.Scale;

    /// <summary>Gets the projected column name when synthesized by a dialect (e.g. Oracle <c>RETURNING ... INTO</c>).</summary>
    public string? SourceColumn => _metadata?.SourceColumn;

    /// <summary>Gets a value indicating whether this parameter receives a database value back after execution.</summary>
    public bool IsOutput => Direction != ParameterDirection.Input;

    /// <summary>
    /// Initializes a standard input-only <see cref="SqlQueryParameter"/> with zero sidecar allocation.
    /// </summary>
    /// <param name="name">The dialect-prefixed parameter name.</param>
    /// <param name="value">The parameter value, or <see langword="null"/>.</param>
    /// <param name="clrType">The declared CLR type of the parameter.</param>
    public SqlQueryParameter(string name, object? value, Type clrType)
    {
        Name = name;
        Value = value;
        ClrType = clrType;
        _metadata = null;
    }

    internal SqlQueryParameter(string name, object? value, Type clrType, SqlQueryParameterMetadata? metadata)
    {
        Name = name;
        Value = value;
        ClrType = clrType;
        _metadata = metadata;
    }

    /// <summary>Gets a value indicating whether this parameter is bound to a strongly typed output handle.</summary>
    public bool HasOutputTarget => _metadata?.OutputTarget is not null;

    /// <summary>
    /// Writes a database-returned value back into the bound output handle, if any.
    /// </summary>
    /// <param name="dbValue">The raw provider value returned by the ADO.NET parameter.</param>
    public void SetOutputValue(object? dbValue) =>
        _metadata?.OutputTarget?.SetDatabaseValue(dbValue is DBNull ? null : dbValue);

    /// <summary>
    /// Gets the converted CLR value currently stored in the bound output handle, if any.
    /// </summary>
    public object? GetOutputValue() => _metadata?.OutputTarget?.GetDatabaseValue();
}

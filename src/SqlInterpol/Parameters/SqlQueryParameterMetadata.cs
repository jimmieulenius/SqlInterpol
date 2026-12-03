using System.Data;

namespace SqlInterpol;

/// <summary>
/// Cold-path sidecar for non-input parameter directions and explicit ADO.NET metadata overrides.
/// Allocated only when <see cref="Direction"/> is not <see cref="ParameterDirection.Input"/>
/// or when any explicit <see cref="DbType"/>, <see cref="Size"/>, <see cref="Precision"/>,
/// <see cref="Scale"/>, or <see cref="SourceColumn"/> is specified.
/// </summary>
internal sealed class SqlQueryParameterMetadata
{
    public ParameterDirection Direction { get; init; } = ParameterDirection.Input;
    public DbType? DbType { get; init; }
    public int? Size { get; init; }
    public byte? Precision { get; init; }
    public byte? Scale { get; init; }
    public string? SourceColumn { get; init; }
    public ISqlQueryOutputTarget? OutputTarget { get; init; }
}

using System.Data.Common;

namespace SqlInterpol.AdoNet;

/// <summary>
/// Pluggable per-provider binding strategy. Provider packages or test fixtures implement this interface
/// (for example, ODP.NET <c>BindByName = true</c>, <c>:</c> prefix stripping, and <c>OracleDecimal</c> unwrapping)
/// so core <c>SqlInterpol</c> stays free of provider assembly dependencies.
/// </summary>
public interface IParameterBinderStrategy
{
    /// <summary>Transforms a dialect-prefixed parameter name before assigning <see cref="DbParameter.ParameterName"/>.</summary>
    string GetParameterName(string name);

    /// <summary>Configures the <see cref="DbCommand"/> before parameters are bound.</summary>
    void ConfigureCommand(DbCommand command);

    /// <summary>Returns <see langword="true"/> to suppress inferred <see cref="System.Data.DbType"/> assignment for <paramref name="clrType"/>.</summary>
    bool ShouldSuppressDbType(Type clrType);

    /// <summary>
    /// Unwraps provider-specific output parameter value types (e.g. ODP.NET <c>OracleDecimal</c>, <c>OracleString</c>)
    /// into standard CLR values before conversion or inspection.
    /// </summary>
    object? NormalizeOutputValue(object? rawValue) => rawValue;
}

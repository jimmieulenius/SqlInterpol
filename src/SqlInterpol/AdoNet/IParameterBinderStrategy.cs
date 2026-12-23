using System.Data;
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
    /// Resolves the effective <see cref="ParameterDirection"/> assigned onto the provider <see cref="DbParameter"/>
    /// for the active <paramref name="commandType"/>.
    /// </summary>
    ParameterDirection GetParameterDirection(ParameterDirection direction, CommandType commandType) => direction;

    /// <summary>
    /// Optional post-execution hook invoked before reading <see cref="DbParameter.Value"/> back into output handles
    /// (for example, reading session variables populated by text-mode procedure calls).
    /// </summary>
    void PopulateOutputParameters(DbCommand command, SqlQueryParameterCollection parameters, int bindStartIndex) { }

    /// <summary>
    /// Optional post-execution hook invoked when outputs are read from a detached <see cref="DbParameter"/> array
    /// (for example, EF Core <c>ExecuteSqlRaw</c> where the underlying <see cref="DbCommand"/> has already been disposed).
    /// </summary>
    void PopulateOutputParameters(
        DbConnection connection,
        DbTransaction? transaction,
        CommandType commandType,
        SqlQueryParameterCollection parameters,
        DbParameter[] dbParameters) { }

    /// <summary>
    /// Unwraps provider-specific output parameter value types (e.g. ODP.NET <c>OracleDecimal</c>, <c>OracleString</c>)
    /// into standard CLR values before conversion or inspection.
    /// </summary>
    object? NormalizeOutputValue(object? rawValue) => rawValue;
}

using System.Data.Common;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using SqlInterpol.AdoNet;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// ODP.NET parameter binder strategy: enables <see cref="OracleCommand.BindByName"/>,
/// strips leading <c>:</c> prefixes from parameter names, and unwraps ODP.NET output wrapper structs
/// (<see cref="OracleDecimal"/>, <see cref="OracleString"/>, etc.) into standard CLR values.
/// </summary>
public sealed class OracleParameterBinderStrategy : IParameterBinderStrategy
{
    public static readonly OracleParameterBinderStrategy Instance = new();

    public string GetParameterName(string name) => name.TrimStart(':');

    public void ConfigureCommand(DbCommand command)
    {
        if (command is OracleCommand oracleCommand)
        {
            oracleCommand.BindByName = true;
        }
    }

    public bool ShouldSuppressDbType(Type clrType) => false;

    public object? NormalizeOutputValue(object? rawValue) => rawValue switch
    {
        null or DBNull => null,
        OracleDecimal od => od.IsNull ? null : od.Value,
        OracleString os => os.IsNull ? null : os.Value,
        OracleDate odt => odt.IsNull ? null : odt.Value,
        OracleTimeStamp ots => ots.IsNull ? null : ots.Value,
        OracleTimeStampTZ otz => otz.IsNull ? null : new DateTimeOffset(otz.Value, otz.GetTimeZoneOffset()),
        OracleBinary ob => ob.IsNull ? null : ob.Value,
        OracleClob clob => clob.IsNull ? null : clob.Value,
        OracleBlob blob => blob.IsNull ? null : blob.Value,
        _ => rawValue
    };
}

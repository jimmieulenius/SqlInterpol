using System.Data;
using System.Data.Common;
using System.Text;
using SqlInterpol.AdoNet;
using SqlInterpol.Dialects;

namespace SqlInterpol.E2E.Tests.Shared.Fixtures;

/// <summary>
/// MySqlConnector parameter binder strategy for <see cref="CommandType.Text"/> execution:
/// coerces wire <see cref="DbParameter.Direction"/> to <see cref="ParameterDirection.Input"/> (since MySqlConnector
/// rejects non-input directions on text commands) and reads <c>@_si_*</c> session variables back into
/// output parameters immediately after execution.
/// </summary>
public sealed class MySqlParameterBinderStrategy : IParameterBinderStrategy
{
    public static readonly MySqlParameterBinderStrategy Instance = new();

    public string GetParameterName(string name) => name;

    public void ConfigureCommand(DbCommand command) { }

    public bool ShouldSuppressDbType(Type clrType) => false;

    public ParameterDirection GetParameterDirection(ParameterDirection direction, CommandType commandType) =>
        commandType == CommandType.Text ? ParameterDirection.Input : direction;

    public void PopulateOutputParameters(
        DbCommand command,
        SqlQueryParameterCollection parameters,
        int bindStartIndex)
    {
        if (command.CommandType != CommandType.Text ||
            command.Connection is not { State: ConnectionState.Open } connection)
        {
            return;
        }

        var span = parameters.AsSpan();
        List<int>? outputIndices = null;
        StringBuilder? selectSql = null;

        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            if (!p.IsOutput || p.SourceColumn is not null)
                continue;

            outputIndices ??= new List<int>(2);
            outputIndices.Add(i);

            if (selectSql is null)
            {
                selectSql = new StringBuilder("SELECT ");
            }
            else
            {
                selectSql.Append(", ");
            }

            selectSql.Append(MySqlDialect.GetSessionOutputVariableName(p.Name));
        }

        if (outputIndices is null || selectSql is null)
            return;

        using var readCmd = connection.CreateCommand();
        readCmd.Transaction = command.Transaction;
        readCmd.CommandText = selectSql.ToString();

        using var reader = readCmd.ExecuteReader();
        if (!reader.Read())
            return;

        for (int ord = 0; ord < outputIndices.Count && ord < reader.FieldCount; ord++)
        {
            int paramOffset = outputIndices[ord];
            command.Parameters[bindStartIndex + paramOffset].Value =
                reader.IsDBNull(ord) ? DBNull.Value : reader.GetValue(ord);
        }
    }
}

using System.Data;
using System.Data.Common;
using Dapper;
using SqlInterpol.AdoNet;
using SqlInterpol.Dialects;

namespace SqlInterpol.Dapper;

/// <summary>
/// Bridges <see cref="SqlQueryResult"/> with Dapper via <see cref="SqlParameterBinder"/> so provider-specific
/// <see cref="IParameterBinderStrategy"/> implementations (Oracle <c>BindByName</c>/unwrapping, MySQL text-mode
/// session-variable outputs, dialect output validation) work identically across ADO.NET and Dapper.
/// </summary>
internal sealed class SqlQueryDynamicParameters(
    SqlQueryResult result,
    IDbConnection? connection,
    IDbTransaction? transaction)
    : SqlMapper.IDynamicParameters, SqlMapper.IParameterCallbacks
{
    private DbCommand? _dbCommand;
    private int _bindStartIndex;
    private IParameterBinderStrategy? _strategy;
    private DbParameter[]? _boundDbParameters;
    private IDataParameter[]? _fallbackParameters;
    private CommandType _commandType = CommandType.Text;
    private int _outputsRead;

    public void AddParameters(IDbCommand command, SqlMapper.Identity identity)
    {
        _commandType = command.CommandType;

        if (command is DbCommand dbCommand)
        {
            _dbCommand = dbCommand;
            _strategy = SqlInterpolAdoNetExtensions.ResolveBinderStrategy(dbCommand);
            var effectiveConnection = dbCommand.Connection ?? connection;
            var dialect = effectiveConnection is not null
                ? SqlDialectFactory.TryResolveConnection(effectiveConnection)
                : null;

            (_bindStartIndex, bool hasOutputs) = SqlParameterBinder.Bind(
                dbCommand,
                result.Parameters,
                dialect,
                _strategy);

            if (hasOutputs)
            {
                var count = result.Parameters.Count;
                _boundDbParameters = new DbParameter[count];
                for (int i = 0; i < count; i++)
                {
                    _boundDbParameters[i] = dbCommand.Parameters[_bindStartIndex + i];
                }
            }

            return;
        }

        // Fallback for non-DbCommand IDbCommand mocks
        var span = result.Parameters.AsSpan();
        var fallback = new IDataParameter[span.Length];
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            var dbParam = command.CreateParameter();
            dbParam.ParameterName = p.Name;
            dbParam.Value = p.Value ?? DBNull.Value;
            dbParam.Direction = p.Direction;

            var dbType = SqlParameterBinder.ResolveDbType(in p);
            if (dbType.HasValue) dbParam.DbType = dbType.Value;
            if (p.Size.HasValue) dbParam.Size = p.Size.Value;
            if (p.Precision.HasValue) dbParam.Precision = p.Precision.Value;
            if (p.Scale.HasValue) dbParam.Scale = p.Scale.Value;

            command.Parameters.Add(dbParam);
            fallback[i] = dbParam;
        }

        _fallbackParameters = fallback;
    }

    void SqlMapper.IParameterCallbacks.OnCompleted() => ReadOutputsCore(commandStillAlive: true);

    internal void EnsureOutputsRead() => ReadOutputsCore(commandStillAlive: false);

    private void ReadOutputsCore(bool commandStillAlive)
    {
        if (Interlocked.Exchange(ref _outputsRead, 1) != 0)
            return;

        if (!SqlParameterBinder.HasOutputParameters(result.Parameters))
            return;

        if (commandStillAlive && _dbCommand is not null)
        {
            SqlParameterBinder.ReadOutputParameters(_dbCommand, result.Parameters, _bindStartIndex, _strategy);
            return;
        }

        if (_boundDbParameters is not null)
        {
            if (_strategy is not null && connection is DbConnection dbConn)
            {
                _strategy.PopulateOutputParameters(
                    dbConn,
                    transaction as DbTransaction,
                    _commandType,
                    result.Parameters,
                    _boundDbParameters);
            }

            SqlParameterBinder.ReadOutputParameters(result.Parameters, _boundDbParameters, _strategy);
            return;
        }

        if (_fallbackParameters is not null)
        {
            var span = result.Parameters.AsSpan();
            for (int i = 0; i < span.Length && i < _fallbackParameters.Length; i++)
            {
                ref readonly var p = ref span[i];
                if (p.IsOutput)
                {
                    p.SetOutputValue(_fallbackParameters[i].Value);
                }
            }
        }
    }
}

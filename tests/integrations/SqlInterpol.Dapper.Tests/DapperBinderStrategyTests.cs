using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;
using SqlInterpol.AdoNet;

namespace SqlInterpol.Dapper.Tests;

public class DapperBinderStrategyTests
{
    private sealed class SyntheticOutputStrategy(int value) : IParameterBinderStrategy
    {
        public sealed record Box(int Value);

        public int PopulateCalls { get; private set; }
        public int NormalizeCalls { get; private set; }

        public string GetParameterName(string name) => name;
        public void ConfigureCommand(DbCommand command) { }
        public bool ShouldSuppressDbType(Type clrType) => false;
        public ParameterDirection GetParameterDirection(ParameterDirection direction, CommandType commandType) =>
            ParameterDirection.Input;

        public void PopulateOutputParameters(DbCommand command, SqlQueryParameterCollection parameters, int bindStartIndex)
        {
            PopulateCalls++;
            command.Parameters[bindStartIndex].Value = new Box(value);
        }

        public object? NormalizeOutputValue(object? rawValue)
        {
            NormalizeCalls++;
            return rawValue is Box b ? b.Value : rawValue;
        }
    }

    private sealed class CustomTrackedSqliteCommand(SqliteCommand inner) : DbCommand
    {
        [AllowNull] public override string CommandText { get => inner.CommandText; set => inner.CommandText = value ?? string.Empty; }
        public override int CommandTimeout { get => inner.CommandTimeout; set => inner.CommandTimeout = value; }
        public override CommandType CommandType { get => inner.CommandType; set => inner.CommandType = value; }
        public override bool DesignTimeVisible { get => inner.DesignTimeVisible; set => inner.DesignTimeVisible = value; }
        public override UpdateRowSource UpdatedRowSource { get => inner.UpdatedRowSource; set => inner.UpdatedRowSource = value; }
        protected override DbConnection? DbConnection { get => inner.Connection; set => inner.Connection = value as SqliteConnection; }
        protected override DbParameterCollection DbParameterCollection => inner.Parameters;
        protected override DbTransaction? DbTransaction { get => inner.Transaction; set => inner.Transaction = value as SqliteTransaction; }
        public override void Cancel() => inner.Cancel();
        public override int ExecuteNonQuery() => inner.ExecuteNonQuery();
        public override object? ExecuteScalar() => inner.ExecuteScalar();
        public override void Prepare() => inner.Prepare();
        protected override DbParameter CreateDbParameter() => inner.CreateParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => inner.ExecuteReader(behavior);
        protected override void Dispose(bool disposing)
        {
            if (disposing) inner.Dispose();
            base.Dispose(disposing);
        }
    }

    private sealed class CustomTrackedSqliteConnection(SqliteConnection inner) : DbConnection
    {
        [AllowNull] public override string ConnectionString { get => inner.ConnectionString; set => inner.ConnectionString = value ?? string.Empty; }
        public override string Database => inner.Database;
        public override string DataSource => inner.DataSource;
        public override string ServerVersion => inner.ServerVersion;
        public override ConnectionState State => inner.State;
        public override void ChangeDatabase(string databaseName) => inner.ChangeDatabase(databaseName);
        public override void Close() => inner.Close();
        public override void Open() => inner.Open();
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => inner.BeginTransaction(isolationLevel);
        protected override DbCommand CreateDbCommand() => new CustomTrackedSqliteCommand(inner.CreateCommand());
        protected override void Dispose(bool disposing)
        {
            if (disposing) inner.Dispose();
            base.Dispose(disposing);
        }
    }

    [Fact]
    public async Task ExecuteAsync_InvokesRegisteredBinderStrategy_AndNormalizesOutput()
    {
        var strategy = new SyntheticOutputStrategy(4242);
        Func<Type, IParameterBinderStrategy?> resolver = t => t == typeof(CustomTrackedSqliteCommand) ? strategy : null;
        SqlInterpolAdoNetExtensions.BinderStrategyResolvers.Add(resolver);

        try
        {
            await using var raw = new SqliteConnection("Data Source=:memory:");
            await raw.OpenAsync();
            await using var conn = new CustomTrackedSqliteConnection(raw);

            var db = SqlBuilder.SqLite();
            var outVal = db.ParameterOut<int>();
            var query = db.Append($"SELECT {outVal}").Build();

            await conn.ExecuteAsync(query);

            Assert.Equal(1, strategy.PopulateCalls);
            Assert.Equal(1, strategy.NormalizeCalls);
            Assert.Equal(4242, outVal.Value);
        }
        finally
        {
            SqlInterpolAdoNetExtensions.BinderStrategyResolvers.Remove(resolver);
        }
    }
}

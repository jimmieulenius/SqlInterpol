using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using SqlInterpol.AdoNet;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using Xunit;

namespace SqlInterpol.Tests.Parameters;

public class ParameterArchitectureTests
{
    [Flags]
    private enum PermissionFlags : long
    {
        None = 0,
        Read = 1,
        Write = 2,
        Admin = 1L << 40
    }

    // ── Phase 0: Collection & Parameter Struct Safety ──────────────────────────

    [Fact]
    public void DefaultCollection_IsSafeOnAllReadOperations_AndThrowsIndexOutOfRange()
    {
        SqlQueryParameterCollection col = default;

        Assert.Empty(col);
        Assert.True(col.AsSpan().IsEmpty);

        int count = 0;
        foreach (ref readonly var _ in col)
        {
            count++;
        }
        Assert.Equal(0, count);

        Assert.Throws<IndexOutOfRangeException>(() => { _ = col[0]; });
        IReadOnlyList<SqlQueryParameter> asList = col;
        Assert.Throws<IndexOutOfRangeException>(() => { _ = asList[0]; });
    }

    [Fact]
    public void ZeroParameterQuery_ReturnsEmptyCollectionWithoutAllocation()
    {
        var db = new SqlBuilder(new SqlServerDialect());
        var result = db.Append($"SELECT 1").Build();

        Assert.Empty(result.Parameters);
        Assert.True(result.Parameters.AsSpan().IsEmpty);
    }

    // ── Phase 1 & 2: Null ClrType Preservation, Enums & Caching ────────────────

    [Fact]
    public void NullInterpolatedValues_StoreNull_AndPreserveDeclaredClrType()
    {
        byte[]? binary = null;
        long? userId = null;
        string? note = null;

        var db = new SqlBuilder(new PostgreSqlDialect());
        var result = db.Append($"SELECT {binary}, {userId}, {note}").Build();

        Assert.Equal(3, result.Parameters.Count);

        Assert.Null(result.Parameters[0].Value);
        Assert.Equal(typeof(byte[]), result.Parameters[0].ClrType);

        Assert.Null(result.Parameters[1].Value);
        Assert.Equal(typeof(long?), result.Parameters[1].ClrType);

        Assert.Null(result.Parameters[2].Value);
        Assert.Equal(typeof(string), result.Parameters[2].ClrType);
    }

    [Fact]
    public void EnumParameters_HonorEnumFormat_IncludingFlagsNullableAndLongBacking()
    {
        var flags = PermissionFlags.Read | PermissionFlags.Admin;
        PermissionFlags? nullFlags = null;

        var intDb = new SqlBuilder(new SqlServerDialect(), new SqlInterpolOptions { EnumFormat = SqlEnumFormat.Integer });
        var intResult = intDb.Append($"SELECT {flags}, {nullFlags}").Build();

        Assert.Equal((long)(PermissionFlags.Read | PermissionFlags.Admin), intResult.Parameters[0].Value);
        Assert.Equal(typeof(long), intResult.Parameters[0].ClrType);
        Assert.Null(intResult.Parameters[1].Value);
        Assert.Equal(typeof(long), intResult.Parameters[1].ClrType);

        var strDb = new SqlBuilder(new SqlServerDialect(), new SqlInterpolOptions { EnumFormat = SqlEnumFormat.String });
        var strResult = strDb.Append($"SELECT {flags}, {nullFlags}").Build();

        Assert.Equal("Read, Admin", strResult.Parameters[0].Value);
        Assert.Equal(typeof(string), strResult.Parameters[0].ClrType);
        Assert.Null(strResult.Parameters[1].Value);
        Assert.Equal(typeof(string), strResult.Parameters[1].ClrType);
    }

    [Fact]
    public void DialectParameterNameCache_ReusesStringsUpTo127_AndSupportsOverflowAndPrefixOverride()
    {
        var dialect = new SqlServerDialect();
        Assert.Same(dialect.GetParameterName(0), dialect.GetParameterName(0));
        Assert.Same(dialect.GetParameterName(127), dialect.GetParameterName(127));
        Assert.Equal("@p128", dialect.GetParameterName(128));

        var db = new SqlBuilder(dialect, new SqlInterpolOptions { ParameterPrefixOverride = "$arg" });
        var result = db.Append($"SELECT {42}").Build();

        Assert.Equal("$arg0", result.Parameters[0].Name);
        Assert.Equal("SELECT $arg0", result.Sql);
    }

    // ── Phase 7: db.In / db.Out / db.InOut ─────────────────────────────────────

    [Fact]
    public void InputAndOutputWrappers_CaptureMetadataWithoutBoxingWrapperType()
    {
        var db = new SqlBuilder(new SqlServerDialect());
        var outId = db.Out<int>();
        var inOutTotal = db.InOut(12.34m, precision: 18, scale: 2);

        var result = db.Append($"EXEC dbo.CreateOrder {db.In("SKU-01", DbType.AnsiString, size: 32)}, {outId}, {inOutTotal}").Build();

        Assert.Equal(3, result.Parameters.Count);

        ref readonly var p0 = ref result.Parameters[0];
        Assert.Equal("SKU-01", p0.Value);
        Assert.Equal(typeof(string), p0.ClrType);
        Assert.Equal(ParameterDirection.Input, p0.Direction);
        Assert.Equal(DbType.AnsiString, p0.DbType);
        Assert.Equal(32, p0.Size);
        Assert.False(p0.IsOutput);

        ref readonly var p1 = ref result.Parameters[1];
        Assert.Null(p1.Value);
        Assert.Equal(typeof(int), p1.ClrType);
        Assert.Equal(ParameterDirection.Output, p1.Direction);
        Assert.True(p1.IsOutput);

        ref readonly var p2 = ref result.Parameters[2];
        Assert.Equal(12.34m, p2.Value);
        Assert.Equal(typeof(decimal), p2.ClrType);
        Assert.Equal(ParameterDirection.InputOutput, p2.Direction);
        Assert.Equal((byte)18, p2.Precision);
        Assert.Equal((byte)2, p2.Scale);
        Assert.True(p2.IsOutput);
    }

    [Fact]
    public void OutputParameterConstructor_RejectsInputDirection()
    {
        Assert.Throws<ArgumentException>(() => new SqlQueryOutputParameter<int>(ParameterDirection.Input));
    }

    [Fact]
    public void OutputConversion_HandlesNonIConvertibleTypes_Enums_AndObjectDbNull()
    {
        var db = new SqlBuilder(new PostgreSqlDialect());
        var outGuidBytes = db.Out<Guid>();
        var outGuidStr = db.Out<Guid>();
        var outDateOnly = db.Out<DateOnly>();
        var outTimeOnly = db.Out<TimeOnly>();
        var outDto = db.Out<DateTimeOffset>();
        var outEnumStr = db.Out<PermissionFlags>();
        var outEnumDecimal = db.Out<PermissionFlags>();
        var outObj = db.Out<object>();

        var result = db.Append(
            $"CALL sp({outGuidBytes}, {outGuidStr}, {outDateOnly}, {outTimeOnly}, {outDto}, {outEnumStr}, {outEnumDecimal}, {outObj})")
            .Build();

        var expectedGuid = Guid.NewGuid();
        result.Parameters[0].SetOutputValue(expectedGuid.ToByteArray());
        result.Parameters[1].SetOutputValue(expectedGuid.ToString());
        result.Parameters[2].SetOutputValue(new DateTime(2026, 12, 3));
        result.Parameters[3].SetOutputValue(new TimeSpan(14, 30, 0));
        result.Parameters[4].SetOutputValue("2026-12-03T14:30:00+01:00");
        result.Parameters[5].SetOutputValue("Read, Write");
        result.Parameters[6].SetOutputValue(3m);
        result.Parameters[7].SetOutputValue(DBNull.Value);

        Assert.Equal(expectedGuid, outGuidBytes.Value);
        Assert.Equal(expectedGuid, outGuidStr.Value);
        Assert.Equal(new DateOnly(2026, 12, 3), outDateOnly.Value);
        Assert.Equal(new TimeOnly(14, 30, 0), outTimeOnly.Value);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 14, 30, 0, TimeSpan.FromHours(1)), outDto.Value);
        Assert.Equal(PermissionFlags.Read | PermissionFlags.Write, outEnumStr.Value);
        Assert.Equal(PermissionFlags.Read | PermissionFlags.Write, outEnumDecimal.Value);
        Assert.Null(outObj.Value);
    }

    // ── Phase 4: SqlParameterBinder, Validation, Strategy & Reader Lifecycle ───

    [Fact]
    public void Binder_DoesNotForceDbTypeOnNonNullInput_ButInfersForNullAndOutput()
    {
        var db = new SqlBuilder(new PostgreSqlDialect());
        var utcNow = DateTime.UtcNow;
        byte[]? nullBytes = null;
        var outId = db.Out<long>();

        var result = db.Append($"SELECT {utcNow}, {nullBytes}, {outId}").Build();
        using var cmd = new FakeDbCommand();

        var (startIndex, hasOutputs) = SqlParameterBinder.Bind(cmd, result.Parameters, new PostgreSqlDialect());

        Assert.Equal(0, startIndex);
        Assert.True(hasOutputs);
        Assert.Equal(3, cmd.Parameters.Count);

        var p0 = (FakeDbParameter)cmd.Parameters[0];
        Assert.False(p0.DbTypeWasExplicitlySet); // Critical for Npgsql UTC DateTime
        Assert.Equal(utcNow, p0.Value);

        var p1 = (FakeDbParameter)cmd.Parameters[1];
        Assert.True(p1.DbTypeWasExplicitlySet);
        Assert.Equal(DbType.Binary, p1.DbType);
        Assert.Equal(DBNull.Value, p1.Value);

        var p2 = (FakeDbParameter)cmd.Parameters[2];
        Assert.True(p2.DbTypeWasExplicitlySet);
        Assert.Equal(DbType.Int64, p2.DbType);
        Assert.Equal(ParameterDirection.Output, p2.Direction);
    }

    [Fact]
    public void Binder_SqlServerValidation_ThrowsOnUnsizedDecimalStringOrBinaryOutputs()
    {
        var dialect = new SqlServerDialect();

        var dbDec = new SqlBuilder(dialect);
        var badDec = dbDec.Out<decimal>();
        var resDec = dbDec.Append($"EXEC sp {badDec}").Build();
        using (var cmd = new FakeDbCommand())
            Assert.Throws<InvalidOperationException>(() => SqlParameterBinder.Bind(cmd, resDec.Parameters, dialect));

        var dbStr = new SqlBuilder(dialect);
        var badStr = dbStr.Out<string>();
        var resStr = dbStr.Append($"EXEC sp {badStr}").Build();
        using (var cmd = new FakeDbCommand())
            Assert.Throws<InvalidOperationException>(() => SqlParameterBinder.Bind(cmd, resStr.Parameters, dialect));

        var dbBin = new SqlBuilder(dialect);
        var badBin = dbBin.Out<byte[]>();
        var resBin = dbBin.Append($"EXEC sp {badBin}").Build();
        using (var cmd = new FakeDbCommand())
            Assert.Throws<InvalidOperationException>(() => SqlParameterBinder.Bind(cmd, resBin.Parameters, dialect));

        // Explicit Precision/Scale and Size succeed cleanly
        var dbGood = new SqlBuilder(dialect);
        var okDec = dbGood.Out<decimal>(precision: 18, scale: 4);
        var okStr = dbGood.Out<string>(size: -1);
        var resGood = dbGood.Append($"EXEC sp {okDec}, {okStr}").Build();
        using var okCmd = new FakeDbCommand();
        SqlParameterBinder.Bind(okCmd, resGood.Parameters, dialect);
        Assert.Equal(2, okCmd.Parameters.Count);
    }

    [Fact]
    public void Binder_Strategy_TransformsNamesConfiguresCommandAndNormalizesOutputs()
    {
        var db = new SqlBuilder(new OracleDialect());
        var outCount = db.Out<int>();
        var result = db.Append($"BEGIN sp({10}, {outCount}); END;").Build();

        var strategy = new FakePrefixStrippingStrategy();
        using var cmd = new FakeDbCommand();
        // Pre-populate an unrelated parameter to verify non-zero bindStartIndex positional readback
        cmd.Parameters.Add(new FakeDbParameter { ParameterName = "preexisting", Value = 999 });

        var (startIndex, hasOutputs) = SqlParameterBinder.Bind(cmd, result.Parameters, new OracleDialect(), strategy);

        Assert.True(strategy.ConfiguredCommand);
        Assert.Equal(1, startIndex);
        Assert.True(hasOutputs);
        Assert.Equal("0", cmd.Parameters[1].ParameterName);
        Assert.Equal("1", cmd.Parameters[2].ParameterName);

        cmd.Parameters[2].Value = "wrapped:42";
        SqlParameterBinder.ReadOutputParameters(cmd, result.Parameters, startIndex, strategy);
        Assert.Equal(42, outCount.Value);
    }

    [Fact]
    public void ExecuteReader_ReadsOutputParametersOnlyAfterReaderDisposal()
    {
        var db = new SqlBuilder(new SqlServerDialect());
        var outTotal = db.Out<int>();
        var result = db.Append($"EXEC dbo.GetItems {outTotal}").Build();

        using var conn = new FakeDbConnection(onReaderDisposed: cmd =>
        {
            cmd.Parameters[0].Value = 777;
        });

        using (var reader = conn.ExecuteReader(result))
        {
            Assert.False(reader.Read());
            // Before reader disposal, output parameter has NOT been populated yet
            Assert.Equal(0, outTotal.Value);
        }

        // After reader disposal, OutputAwareDbDataReader flushes output parameters
        Assert.Equal(777, outTotal.Value);
    }

    // ── Minimal Fake ADO.NET Primitives ────────────────────────────────────────

    private sealed class FakePrefixStrippingStrategy : IParameterBinderStrategy
    {
        public bool ConfiguredCommand { get; private set; }
        public string GetParameterName(string name) => name.TrimStart(':');
        public void ConfigureCommand(DbCommand command) => ConfiguredCommand = true;
        public bool ShouldSuppressDbType(Type clrType) => false;
        public object? NormalizeOutputValue(object? rawValue) =>
            rawValue is string s && s.StartsWith("wrapped:", StringComparison.Ordinal)
                ? int.Parse(s["wrapped:".Length..])
                : rawValue;
    }

    private sealed class FakeDbConnection(Action<FakeDbCommand>? onReaderDisposed = null) : DbConnection
    {
        [AllowNull] public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "Fake";
        public override string DataSource => "Fake";
        public override string ServerVersion => "1.0";
        public override ConnectionState State => ConnectionState.Open;
        public override void ChangeDatabase(string databaseName) { }
        public override void Close() { }
        public override void Open() { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
        protected override DbCommand CreateDbCommand() => new FakeDbCommand(onReaderDisposed);
    }

    private sealed class FakeDbCommand(Action<FakeDbCommand>? onReaderDisposed = null) : DbCommand
    {
        private readonly FakeDbParameterCollection _parameters = new();
        [AllowNull] public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; } = CommandType.Text;
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; }
        protected override DbParameterCollection DbParameterCollection => _parameters;
        protected override DbTransaction? DbTransaction { get; set; }
        public override void Cancel() { }
        public override int ExecuteNonQuery() => 1;
        public override object? ExecuteScalar() => null;
        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => new FakeDbParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
            new FakeDbDataReader(() => onReaderDisposed?.Invoke(this));
    }

    private sealed class FakeDbParameter : DbParameter
    {
        private DbType _dbType;
        public bool DbTypeWasExplicitlySet { get; private set; }
        public override DbType DbType { get => _dbType; set { _dbType = value; DbTypeWasExplicitlySet = true; } }
        public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public override bool IsNullable { get; set; }
        [AllowNull] public override string ParameterName { get; set; } = string.Empty;
        public override int Size { get; set; }
        public override byte Precision { get; set; }
        public override byte Scale { get; set; }
        [AllowNull] public override string SourceColumn { get; set; } = string.Empty;
        public override bool SourceColumnNullMapping { get; set; }
        public override object? Value { get; set; }
        public override void ResetDbType() => DbTypeWasExplicitlySet = false;
    }

    private sealed class FakeDbParameterCollection : DbParameterCollection
    {
        private readonly List<DbParameter> _items = [];
        public override int Count => _items.Count;
        public override object SyncRoot => ((ICollection)_items).SyncRoot;
        public override int Add(object value) { _items.Add((DbParameter)value); return _items.Count - 1; }
        public override void AddRange(Array values) { foreach (var v in values) Add(v!); }
        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains((DbParameter)value);
        public override bool Contains(string value) => IndexOf(value) >= 0;
        public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        public override int IndexOf(object value) => _items.IndexOf((DbParameter)value);
        public override int IndexOf(string parameterName) => _items.FindIndex(p => p.ParameterName == parameterName);
        public override void Insert(int index, object value) => _items.Insert(index, (DbParameter)value);
        public override void Remove(object value) => _items.Remove((DbParameter)value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { int i = IndexOf(parameterName); if (i >= 0) _items.RemoveAt(i); }
        protected override DbParameter GetParameter(int index) => _items[index];
        protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = value;
    }

    private sealed class FakeDbDataReader(Action? onDisposed) : DbDataReader
    {
        private bool _closed;
        public override object this[int ordinal] => throw new NotSupportedException();
        public override object this[string name] => throw new NotSupportedException();
        public override int Depth => 0;
        public override int FieldCount => 0;
        public override bool HasRows => false;
        public override bool IsClosed => _closed;
        public override int RecordsAffected => 1;
        public override bool GetBoolean(int ordinal) => throw new NotSupportedException();
        public override byte GetByte(int ordinal) => throw new NotSupportedException();
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => throw new NotSupportedException();
        public override char GetChar(int ordinal) => throw new NotSupportedException();
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => throw new NotSupportedException();
        public override string GetDataTypeName(int ordinal) => throw new NotSupportedException();
        public override DateTime GetDateTime(int ordinal) => throw new NotSupportedException();
        public override decimal GetDecimal(int ordinal) => throw new NotSupportedException();
        public override double GetDouble(int ordinal) => throw new NotSupportedException();
        public override Type GetFieldType(int ordinal) => throw new NotSupportedException();
        public override float GetFloat(int ordinal) => throw new NotSupportedException();
        public override Guid GetGuid(int ordinal) => throw new NotSupportedException();
        public override short GetInt16(int ordinal) => throw new NotSupportedException();
        public override int GetInt32(int ordinal) => throw new NotSupportedException();
        public override long GetInt64(int ordinal) => throw new NotSupportedException();
        public override string GetName(int ordinal) => throw new NotSupportedException();
        public override int GetOrdinal(string name) => throw new NotSupportedException();
        public override string GetString(int ordinal) => throw new NotSupportedException();
        public override object GetValue(int ordinal) => throw new NotSupportedException();
        public override int GetValues(object[] values) => 0;
        public override bool IsDBNull(int ordinal) => true;
        public override bool NextResult() => false;
        public override bool Read() => false;
        public override IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_closed)
            {
                _closed = true;
                onDisposed?.Invoke();
            }
            base.Dispose(disposing);
        }
    }
}

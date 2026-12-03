using System.Collections;
using System.Data;
using System.Data.Common;

namespace SqlInterpol.AdoNet;

/// <summary>
/// Synthesizes a single-row <see cref="DbDataReader"/> from <see cref="SqlQueryParameter.SourceColumn"/>
/// output parameters when a DML statement with <c>RETURNING ... INTO</c> produces no result-set columns.
/// </summary>
internal sealed class SynthesizedOutputDbDataReader : DbDataReader
{
    private readonly string[] _names;
    private readonly Type[] _types;
    private readonly object[]? _row;
    private readonly int _recordsAffected;
    private readonly DbConnection? _connectionToClose;
    private int _rowIndex = -1;
    private bool _closed;

    private SynthesizedOutputDbDataReader(
        string[] names,
        Type[] types,
        object[]? row,
        int recordsAffected,
        DbConnection? connectionToClose)
    {
        _names = names;
        _types = types;
        _row = row;
        _recordsAffected = recordsAffected;
        _connectionToClose = connectionToClose;
    }

    internal static SynthesizedOutputDbDataReader Create(
        DbCommand command,
        SqlQueryParameterCollection parameters,
        int bindStartIndex,
        int recordsAffected,
        IParameterBinderStrategy? strategy,
        DbConnection? connectionToClose = null)
    {
        var span = parameters.AsSpan();
        int colCount = 0;
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i].IsOutput && span[i].SourceColumn is not null)
                colCount++;
        }

        var names = new string[colCount];
        var types = new Type[colCount];
        var row = recordsAffected == 0 ? null : new object[colCount];

        int col = 0;
        for (int i = 0; i < span.Length; i++)
        {
            ref readonly var p = ref span[i];
            if (!p.IsOutput || p.SourceColumn is null)
                continue;

            names[col] = p.SourceColumn;
            types[col] = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;

            if (row is not null)
            {
                var raw = command.Parameters[bindStartIndex + i].Value;
                if (strategy is not null)
                    raw = strategy.NormalizeOutputValue(raw);
                row[col] = raw is null or DBNull ? DBNull.Value : raw;
            }

            col++;
        }

        return new SynthesizedOutputDbDataReader(names, types, row, recordsAffected, connectionToClose);
    }

    public override object this[int ordinal] => GetValue(ordinal);
    public override object this[string name] => GetValue(GetOrdinal(name));
    public override int Depth => 0;
    public override int FieldCount => _names.Length;
    public override bool HasRows => _row is not null;
    public override bool IsClosed => _closed;
    public override int RecordsAffected => _recordsAffected;

    public override string GetName(int ordinal) => _names[ordinal];
    public override Type GetFieldType(int ordinal) => _types[ordinal];
    public override string GetDataTypeName(int ordinal) => _types[ordinal].Name;

    public override int GetOrdinal(string name)
    {
        for (int i = 0; i < _names.Length; i++)
        {
            if (string.Equals(_names[i], name, StringComparison.Ordinal))
                return i;
        }
        for (int i = 0; i < _names.Length; i++)
        {
            if (string.Equals(_names[i], name, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        throw new IndexOutOfRangeException($"Column '{name}' was not found.");
    }

    public override object GetValue(int ordinal)
    {
        if (_closed)
            throw new InvalidOperationException("Invalid attempt to read when reader is closed.");
        if (_row is null || _rowIndex != 0)
            throw new InvalidOperationException("No data exists for the row/column.");
        return _row[ordinal];
    }

    public override int GetValues(object[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        int count = Math.Min(values.Length, _names.Length);
        for (int i = 0; i < count; i++)
            values[i] = GetValue(i);
        return count;
    }

    public override bool IsDBNull(int ordinal) => GetValue(ordinal) is DBNull;

    public override T GetFieldValue<T>(int ordinal)
    {
        var val = GetValue(ordinal);
        if (val is DBNull)
        {
            if (default(T) is null)
                return default!;
            throw new InvalidCastException($"Column '{_names[ordinal]}' contains a null value.");
        }
        return SqlOutputConverter.ConvertFromDb<T>(val)!;
    }

    public override bool GetBoolean(int ordinal) => GetFieldValue<bool>(ordinal);
    public override byte GetByte(int ordinal) => GetFieldValue<byte>(ordinal);
    public override char GetChar(int ordinal) => GetFieldValue<char>(ordinal);
    public override DateTime GetDateTime(int ordinal) => GetFieldValue<DateTime>(ordinal);
    public override decimal GetDecimal(int ordinal) => GetFieldValue<decimal>(ordinal);
    public override double GetDouble(int ordinal) => GetFieldValue<double>(ordinal);
    public override float GetFloat(int ordinal) => GetFieldValue<float>(ordinal);
    public override Guid GetGuid(int ordinal) => GetFieldValue<Guid>(ordinal);
    public override short GetInt16(int ordinal) => GetFieldValue<short>(ordinal);
    public override int GetInt32(int ordinal) => GetFieldValue<int>(ordinal);
    public override long GetInt64(int ordinal) => GetFieldValue<long>(ordinal);
    public override string GetString(int ordinal) => GetFieldValue<string>(ordinal);

    public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length)
    {
        var bytes = GetFieldValue<byte[]>(ordinal);
        if (buffer is null) return bytes.Length;
        int toCopy = (int)Math.Min(length, Math.Max(0, bytes.Length - dataOffset));
        Array.Copy(bytes, (int)dataOffset, buffer, bufferOffset, toCopy);
        return toCopy;
    }

    public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length)
    {
        var str = GetFieldValue<string>(ordinal);
        if (buffer is null) return str.Length;
        int toCopy = (int)Math.Min(length, Math.Max(0, str.Length - dataOffset));
        str.CopyTo((int)dataOffset, buffer, bufferOffset, toCopy);
        return toCopy;
    }

    public override bool Read()
    {
        if (_closed)
            throw new InvalidOperationException("Invalid attempt to call Read when reader is closed.");
        if (_row is not null && _rowIndex == -1)
        {
            _rowIndex = 0;
            return true;
        }
        _rowIndex = 1;
        return false;
    }

    public override Task<bool> ReadAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<bool>(cancellationToken)
            : Task.FromResult(Read());

    public override bool NextResult()
    {
        _rowIndex = 1;
        return false;
    }

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<bool>(cancellationToken)
            : Task.FromResult(NextResult());

    public override IEnumerator GetEnumerator() => new DbEnumerator(this, closeReader: false);

    public override void Close()
    {
        if (!_closed)
        {
            _closed = true;
            _connectionToClose?.Close();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Close();
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        if (!_closed)
        {
            _closed = true;
            if (_connectionToClose is not null)
                await _connectionToClose.CloseAsync().ConfigureAwait(false);
        }
        await base.DisposeAsync().ConfigureAwait(false);
    }
}

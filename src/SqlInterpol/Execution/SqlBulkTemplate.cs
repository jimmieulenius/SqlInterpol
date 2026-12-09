using System.Text;
using SqlInterpol.Configuration;

namespace SqlInterpol.Execution;

/// <summary>
/// A high-performance bulk SQL template (e.g. bulk INSERTs) that loops over a collection,
/// dynamically adapting layout formatting based on context configuration options.
/// </summary>
public class SqlBulkTemplate : ISqlTemplate
{
    private readonly string _insertPrefix;
    private readonly string _rowFormat;
    private readonly Func<object, object?[]> _rowExtractor;
    private readonly string? _customSeparator;
    private readonly Type[]? _columnTypes;

    /// <summary>
    /// Initializes a new <see cref="SqlBulkTemplate"/> from a pre-rendered INSERT prefix.
    /// </summary>
    public SqlBulkTemplate(
        string insertPrefix,
        string rowFormat,
        Func<object, object?[]> rowExtractor,
        string? customSeparator = null,
        Type[]? columnTypes = null)
    {
        _insertPrefix = insertPrefix;
        _rowFormat = rowFormat;
        _rowExtractor = rowExtractor;
        _customSeparator = customSeparator;
        _columnTypes = columnTypes;
    }

    /// <summary>
    /// Initializes a new <see cref="SqlBulkTemplate"/> from explicit table name and column list.
    /// </summary>
    public SqlBulkTemplate(
        string tableName,
        IReadOnlyList<string> columnNames,
        string rowFormat,
        Func<object, object?[]> rowExtractor,
        string? customSeparator = null,
        Type[]? columnTypes = null)
        : this($"INSERT INTO {tableName} ({string.Join(", ", columnNames)})", rowFormat, rowExtractor, customSeparator, columnTypes) { }

    /// <inheritdoc />
    public string Render(ISqlContext context, object? arguments = null)
    {
        if (arguments is not System.Collections.IEnumerable items || arguments is string)
        {
            return $"{_insertPrefix}{Environment.NewLine}{SqlKeyword.Values}";
        }

        if (!context.Dialect.SupportedFeatures.Contains(SqlFeature.MultiRowInsertValues))
        {
            var buffered = new List<object>();
            foreach (object item in items) buffered.Add(item);

            if (buffered.Count > 1)
            {
                var internalCtx = context as ISqlContextInternal;
                var rows = new List<IReadOnlyList<(string ParameterName, Type ClrType)>>(buffered.Count);

                for (int r = 0; r < buffered.Count; r++)
                {
                    var vals = _rowExtractor(buffered[r]);
                    var rowEntries = new (string ParameterName, Type ClrType)[vals.Length];
                    for (int c = 0; c < vals.Length; c++)
                    {
                        var clrType = _columnTypes is not null && c < _columnTypes.Length
                            ? _columnTypes[c]
                            : vals[c]?.GetType() ?? typeof(object);
                        string paramName = context.AddParameter(vals[c], clrType);
                        Type resolvedType = internalCtx is not null && internalCtx.TryGetParameter(paramName, out var qp)
                            ? qp.ClrType
                            : clrType;
                        rowEntries[c] = (paramName, resolvedType);
                    }
                    rows.Add(rowEntries);
                }

                return $"{_insertPrefix}{Environment.NewLine}{context.Dialect.RenderMultiRowInsertBody(rows, context)}";
            }

            items = buffered;
        }

        var baseSeparator = _customSeparator ?? context.Options.Value.CollectionSeparator;
        var sb = new StringBuilder();

        if (context.Options.CollectionLayout == SqlCollectionLayout.Vertical)
        {
            var separator = $"{baseSeparator.TrimEnd()}{Environment.NewLine}";
            sb.Append($"{_insertPrefix}{Environment.NewLine}{SqlKeyword.Values}{Environment.NewLine}");

            bool first = true;
            foreach (object item in items)
            {
                if (!first) sb.Append(separator);
                var vals = _rowExtractor(item);
                var paramNames = new string[vals.Length];
                for (int i = 0; i < vals.Length; i++)
                {
                    var clrType = _columnTypes is not null && i < _columnTypes.Length
                        ? _columnTypes[i]
                        : vals[i]?.GetType() ?? typeof(object);
                    paramNames[i] = context.AddParameter(vals[i], clrType);
                }
                sb.Append('(');
                sb.AppendFormat(_rowFormat.Trim('(', ')'), (object[])paramNames);
                sb.Append(Environment.NewLine);
                sb.Append(')');
                first = false;
            }
        }
        else
        {
            var separator = baseSeparator;
            sb.Append($"{_insertPrefix}{Environment.NewLine}{SqlKeyword.Values} ");

            bool first = true;
            foreach (object item in items)
            {
                if (!first) sb.Append(separator);
                var vals = _rowExtractor(item);
                var paramNames = new string[vals.Length];
                for (int i = 0; i < vals.Length; i++)
                {
                    var clrType = _columnTypes is not null && i < _columnTypes.Length
                        ? _columnTypes[i]
                        : vals[i]?.GetType() ?? typeof(object);
                    paramNames[i] = context.AddParameter(vals[i], clrType);
                }
                sb.AppendFormat(_rowFormat, (object[])paramNames);
                first = false;
            }
        }

        return sb.ToString();
    }
}

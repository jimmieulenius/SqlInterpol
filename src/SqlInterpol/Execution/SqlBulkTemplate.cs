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

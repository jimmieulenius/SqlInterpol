using System.Collections;
using SqlInterpol.Configuration;

namespace SqlInterpol.Execution;

/// <summary>
/// A high-performance batch SQL template (e.g., Batched Updates or Deletes) that loops over a collection,
/// emitting one SQL statement per row and delegating multi-statement batch framing to the active dialect.
/// </summary>
/// <param name="statementFormat">The baseline statement format string to loop over.</param>
/// <param name="rowExtractor">A delegate used to extract parameter values from a given row payload.</param>
/// <param name="columnTypes">Optional declared CLR types corresponding to each extracted column value.</param>
public class SqlBatchTemplate(string statementFormat, Func<object, object?[]> rowExtractor, Type[]? columnTypes = null) : ISqlTemplate
{
    private readonly string _statementFormat = statementFormat;
    private readonly Func<object, object?[]> _rowExtractor = rowExtractor;
    private readonly Type[]? _columnTypes = columnTypes;

    /// <inheritdoc />
    public string Render(ISqlContext context, object? arguments = null)
    {
        if (arguments is not IEnumerable items || arguments is string) return string.Empty;

        var statements = new List<string>();
        var boundParams = new List<(string ParameterName, Type ClrType)>();

        foreach (object item in items)
        {
            var vals = _rowExtractor(item);
            var paramNames = new string[vals.Length];
            for (int i = 0; i < vals.Length; i++)
            {
                var clrType = _columnTypes is not null && i < _columnTypes.Length
                    ? _columnTypes[i]
                    : vals[i]?.GetType() ?? typeof(object);
                var paramName = context.AddParameter(vals[i], clrType);
                paramNames[i] = paramName;
                boundParams.Add((paramName, clrType));
            }

            statements.Add(string.Format(_statementFormat, (object[])paramNames));
        }

        if (statements.Count == 0) return string.Empty;
        if (statements.Count == 1) return statements[0];

        return context.Dialect.RenderBatch(statements, boundParams, context);
    }
}

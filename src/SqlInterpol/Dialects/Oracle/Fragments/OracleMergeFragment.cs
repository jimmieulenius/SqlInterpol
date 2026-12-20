using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.Oracle;

/// <summary>
/// Renders an Oracle-compatible <c>MERGE INTO</c> statement for <c>ON CONFLICT DO UPDATE SET</c> transpilation
/// (using <c>FROM DUAL</c>, parenthesized <c>ON (...)</c>, unaliased-<c>AS</c> table aliases, and no trailing semicolon).
/// </summary>
public sealed class OracleMergeFragment(SqlMergeUpsertModel model) : ISqlFragment
{
    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
    {
        var nl = Environment.NewLine;
        var target = model.TargetTable.ToSql(context);
        var insertCols = model.RenderInsertColumns(context);
        var rows = model.RenderSourceRows(context);

        var selectRows = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            var projections = new string[insertCols.Count];
            for (int c = 0; c < insertCols.Count; c++)
            {
                projections[c] = $"{row[c].ValueSql} AS {insertCols[c]}";
            }
            selectRows.Add($"SELECT {string.Join(", ", projections)} FROM DUAL");
        }

        var usingClause = $"USING ({string.Join($"{nl}UNION ALL{nl}", selectRows)}) source";
        var onClause = model.RenderOnCondition(context);
        var updateSets = model.RenderUpdateAssignments(context, targetAliasPrefix: "target");
        var insertVals = insertCols.Select(c => $"source.{c}");

        return $"MERGE INTO {target} target{nl}{usingClause}{nl}ON ({onClause}){nl}WHEN MATCHED THEN{nl}  UPDATE SET {string.Join(", ", updateSets)}{nl}WHEN NOT MATCHED THEN{nl}  INSERT ({string.Join(", ", insertCols)}){nl}  VALUES ({string.Join(", ", insertVals)})";
    }
}

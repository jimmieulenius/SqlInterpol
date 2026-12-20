using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.Firebird;

/// <summary>
/// Renders a Firebird 3.0+ <c>MERGE INTO</c> statement for <c>ON CONFLICT DO UPDATE SET</c> transpilation
/// using explicitly typed <c>CAST(@pN AS type)</c> projections over <c>RDB$DATABASE</c>.
/// </summary>
public sealed class FirebirdMergeFragment(SqlMergeUpsertModel model) : ISqlFragment
{
    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
    {
        var nl = Environment.NewLine;
        var target = model.TargetTable.ToSql(context);
        var insertCols = model.RenderInsertColumns(context);
        var rows = model.RenderSourceRows(context);
        var internalCtx = context as ISqlContextInternal;

        var selectRows = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            var projections = new string[insertCols.Count];
            for (int c = 0; c < insertCols.Count; c++)
            {
                var (valSql, clrType, paramName) = row[c];
                string? fbType = null;
                bool mapped = false;

                if (internalCtx is not null && paramName is not null && internalCtx.TryGetParameter(paramName, out var qp))
                {
                    mapped = FirebirdDialect.TryGetSqlTypeName(in qp, out fbType);
                }
                else if (clrType is not null)
                {
                    mapped = FirebirdDialect.TryGetSqlTypeName(clrType, null, null, null, out fbType);
                }

                string projectedExpr = mapped && !string.IsNullOrEmpty(fbType)
                    ? $"CAST({valSql} AS {fbType})"
                    : valSql;

                projections[c] = $"{projectedExpr} AS {insertCols[c]}";
            }
            selectRows.Add($"SELECT {string.Join(", ", projections)} FROM RDB$DATABASE");
        }

        var usingClause = $"USING ({string.Join($"{nl}UNION ALL{nl}", selectRows)}) AS source";
        var onClause = model.RenderOnCondition(context);
        var updateSets = model.RenderUpdateAssignments(context, targetAliasPrefix: null);
        var insertVals = insertCols.Select(c => $"source.{c}");

        return $"MERGE INTO {target} AS target{nl}{usingClause}{nl}ON ({onClause}){nl}WHEN MATCHED THEN{nl}  UPDATE SET {string.Join(", ", updateSets)}{nl}WHEN NOT MATCHED THEN{nl}  INSERT ({string.Join(", ", insertCols)}){nl}  VALUES ({string.Join(", ", insertVals)})";
    }
}

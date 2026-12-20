using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.SqlServer;

/// <summary>
/// A helper fragment that renders an ANSI MERGE statement for SQL Server's upsert
/// (<c>ON CONFLICT DO UPDATE SET</c>) transpilation.
/// </summary>
public class SqlServerMergeFragment : ISqlFragment
{
    private readonly SqlMergeUpsertModel _model;

    public SqlServerMergeFragment(
        ISqlEntityBase targetTable,
        SqlInsertValuesFragment insertFragment,
        IReadOnlyList<ISqlProjection> conflictColumns,
        SqlSetFragment updateFragment)
        : this(new SqlMergeUpsertModel(targetTable, conflictColumns, insertFragment, null, null, updateFragment, null))
    {
    }

    public SqlServerMergeFragment(SqlMergeUpsertModel model)
    {
        _model = model;
    }

    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
    {
        var target = _model.TargetTable.ToSql(context);
        var insertCols = _model.RenderInsertColumns(context);
        var sourceRows = _model.RenderSourceRows(context)
            .Select(row => $"({string.Join(", ", row.Select(cell => cell.ValueSql))})");

        var usingClause = $"USING (VALUES {string.Join(", ", sourceRows)}) AS source({string.Join(", ", insertCols)})";
        var onClause = _model.RenderOnCondition(context);
        var updateSets = _model.RenderUpdateAssignments(context, targetAliasPrefix: "target");
        var insertVals = insertCols.Select(c => $"source.{c}");

        var nl = Environment.NewLine;
        return $"MERGE INTO {target} AS target{nl}{usingClause}{nl}ON {onClause}{nl}WHEN MATCHED THEN{nl}  UPDATE SET {string.Join(", ", updateSets)}{nl}WHEN NOT MATCHED THEN{nl}  INSERT ({string.Join(", ", insertCols)}){nl}  VALUES ({string.Join(", ", insertVals)});";
    }
}

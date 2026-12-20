using System.Text;
using System.Text.RegularExpressions;
using SqlInterpol.Configuration;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;

namespace SqlInterpol.Segments;

/// <summary>
/// Normalized representation of an <c>INSERT ... ON CONFLICT (...) DO UPDATE SET ...</c> statement
/// used by dialect-owned <c>MERGE</c> fragments (SQL Server, Oracle, Firebird).
/// Supports both DTO/template fragments (<see cref="SqlInsertValuesFragment"/> / <see cref="SqlSetFragment"/>)
/// and explicit column/value SQL segments.
/// </summary>
public sealed partial class SqlMergeUpsertModel
{
    [GeneratedRegex(@"\bEXCLUDED\.", RegexOptions.IgnoreCase)]
    private static partial Regex ExcludedPrefixRegex();

    public ISqlEntityBase TargetTable { get; }
    public IReadOnlyList<ISqlProjection> ConflictColumns { get; }
    public SqlInsertValuesFragment? InsertFragment { get; }
    public IReadOnlyList<ISqlProjection>? ManualInsertColumns { get; }
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<SqlSegment>>>? ManualInsertRows { get; }
    public SqlSetFragment? UpdateFragment { get; }
    public IReadOnlyList<(ISqlProjection Column, IReadOnlyList<SqlSegment> ValueSegments)>? ManualUpdateAssignments { get; }

    public SqlMergeUpsertModel(
        ISqlEntityBase targetTable,
        IReadOnlyList<ISqlProjection> conflictColumns,
        SqlInsertValuesFragment? insertFragment,
        IReadOnlyList<ISqlProjection>? manualInsertColumns,
        IReadOnlyList<IReadOnlyList<IReadOnlyList<SqlSegment>>>? manualInsertRows,
        SqlSetFragment? updateFragment,
        IReadOnlyList<(ISqlProjection Column, IReadOnlyList<SqlSegment> ValueSegments)>? manualUpdateAssignments)
    {
        TargetTable = targetTable;
        ConflictColumns = conflictColumns;
        InsertFragment = insertFragment;
        ManualInsertColumns = manualInsertColumns;
        ManualInsertRows = manualInsertRows;
        UpdateFragment = updateFragment;
        ManualUpdateAssignments = manualUpdateAssignments;
    }

    public List<string> RenderInsertColumns(ISqlContext context)
    {
        if (InsertFragment is not null)
        {
            return InsertFragment.Assignments[0]
                .Select(a => a.Reference.ToSql(context, SqlRenderMode.BaseName))
                .ToList();
        }

        return ManualInsertColumns!
            .Select(c => c.ToSql(context, SqlRenderMode.BaseName))
            .ToList();
    }

    /// <summary>
    /// Materializes each source row as ordered <c>(ValueSql, ClrType, ParameterName)</c> entries.
    /// </summary>
    public List<List<(string ValueSql, Type? ClrType, string? ParameterName)>> RenderSourceRows(ISqlContext context)
    {
        var result = new List<List<(string ValueSql, Type? ClrType, string? ParameterName)>>();

        if (InsertFragment is not null)
        {
            foreach (var row in InsertFragment.Assignments)
            {
                var entries = new List<(string ValueSql, Type? ClrType, string? ParameterName)>(row.Count);
                foreach (var assignment in row)
                {
                    string valSql = assignment.ToSql(context).Split('=').Last().Trim();
                    Type? clrType = assignment is SqlAssignmentFragment saf ? saf.ClrType : null;
                    entries.Add((valSql, clrType, valSql));
                }
                result.Add(entries);
            }

            return result;
        }

        foreach (var row in ManualInsertRows!)
        {
            var entries = new List<(string ValueSql, Type? ClrType, string? ParameterName)>(row.Count);
            foreach (var cellSegments in row)
            {
                string? singleParamName = cellSegments.Count == 1 &&
                    cellSegments[0].Type == SqlSegmentType.Parameter &&
                    cellSegments[0].Value is string pName
                    ? pName
                    : null;

                string valSql = RenderSegments(context, cellSegments).Trim();
                entries.Add((valSql, cellSegments.Count == 1 ? cellSegments[0].ClrType : null, singleParamName));
            }
            result.Add(entries);
        }

        return result;
    }

    public string RenderOnCondition(ISqlContext context, string targetAlias = "target", string sourceAlias = "source")
    {
        return string.Join(
            " AND ",
            ConflictColumns.Select(c =>
            {
                string col = c.ToSql(context, SqlRenderMode.BaseName);
                return $"{targetAlias}.{col} = {sourceAlias}.{col}";
            }));
    }

    public List<string> RenderUpdateAssignments(ISqlContext context, string? targetAliasPrefix, string sourceAlias = "source")
    {
        string lhsPrefix = string.IsNullOrEmpty(targetAliasPrefix) ? string.Empty : $"{targetAliasPrefix}.";

        if (UpdateFragment is not null)
        {
            return UpdateFragment.Assignments.Select(a =>
            {
                string colBaseName = a.Reference.ToSql(context, SqlRenderMode.BaseName);
                string valueExpr = a is SqlExcludedAssignmentFragment
                    ? $"{sourceAlias}.{colBaseName}"
                    : a.ToSql(context).Split('=').Last().Trim();
                return $"{lhsPrefix}{colBaseName} = {valueExpr}";
            }).ToList();
        }

        return ManualUpdateAssignments!.Select(item =>
        {
            string colBaseName = item.Column.ToSql(context, SqlRenderMode.BaseName);
            string valueExpr = RenderSegments(context, item.ValueSegments).Trim();
            if (valueExpr.Contains("EXCLUDED.", StringComparison.OrdinalIgnoreCase))
            {
                valueExpr = ExcludedPrefixRegex().Replace(valueExpr, $"{sourceAlias}.");
            }
            return $"{lhsPrefix}{colBaseName} = {valueExpr}";
        }).ToList();
    }

    private static string RenderSegments(ISqlContext context, IReadOnlyList<SqlSegment> segments)
    {
        var renderer = context.Options.Renderer ?? SqlSegmentRenderer.Instance;
        var sb = new StringBuilder();
        for (int i = 0; i < segments.Count; i++)
        {
            sb.Append(renderer.Render(context, segments[i], i, segments));
        }
        return sb.ToString();
    }
}

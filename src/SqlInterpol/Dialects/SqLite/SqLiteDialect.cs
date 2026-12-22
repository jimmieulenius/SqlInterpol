using System.Collections.Frozen;
using System.Collections.Generic;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects.SqLite;
using SqlInterpol.Pipeline;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects;

/// <summary>
/// The SQLite dialect: double-quote identifiers, 1-based <c>@pN</c> parameters, 
/// and support for standard ON CONFLICT upsert syntax. Ignores unsupported locking hints.
/// </summary>
[SqlDialect(
    OpenQuote = _openQuote,
    CloseQuote = _closeQuote,
    SupportedFeatures = [
        SqlFeature.Returning, SqlFeature.OnConflict, SqlFeature.CreateTableAsSelect,
        SqlFeature.MultiTableUpdate, SqlFeature.MultiTableDelete,
        SqlFeature.TrailingStatementSemicolon, SqlFeature.UntypedSelectParameters, SqlFeature.MultiRowInsertValues,
        SqlFeature.Intersect, SqlFeature.Except
    ])]
public class SqLiteDialect : SqlDialectBase
{
    private const string _openQuote = "\"";
    private const string _closeQuote = "\"";

    /// <inheritdoc />
    public override SqlDialectKind Kind => SqlDialectKind.SqLite;
    
    /// <inheritdoc />
    public override string OpenQuote => _openQuote;
    
    /// <inheritdoc />
    public override string CloseQuote => _closeQuote;
    
    /// <inheritdoc />
    public override string ParameterPrefix => "@p";

    /// <inheritdoc />
    public override string QuoteEntityName(string table, string? schema = null)
    {
        // SQLite does not support database schemas. 
        // We intentionally discard the schema to prevent syntax errors.
        return QuoteIdentifier(table);
    }
    
    private static readonly FrozenSet<SqlFeature> _supportedFeatures = FrozenSet.ToFrozenSet(
        [
            SqlFeature.Returning,
            SqlFeature.OnConflict,
            SqlFeature.CreateTableAsSelect,
            SqlFeature.MultiTableUpdate,
            SqlFeature.MultiTableDelete,
            SqlFeature.TrailingStatementSemicolon,
            SqlFeature.UntypedSelectParameters,
            SqlFeature.MultiRowInsertValues,
            SqlFeature.Intersect,
            SqlFeature.Except
        ]);

    /// <inheritdoc />
    public override IReadOnlySet<SqlFeature> SupportedFeatures => _supportedFeatures;

    /// <summary>
    /// Injects the SQLite-specific syntax rewriter into the segment processing pipeline.
    /// </summary>
    public override SqlInterpolOptions GetDefaultOptions() 
    { 
        var options = base.GetDefaultOptions() with { ParameterIndexStart = 1 };
        options.Rewriters.Add(new SqLiteSyntaxRewriter());
        return options;
    }

    /// <inheritdoc />
    protected override string RenderProcedureCall(SqlProcedureCallFragment fragment, ISqlContext context) =>
        throw new SqlDialectException(Kind.ToString(), "CALL");

    /// <inheritdoc />
    public override string RenderFragment(ISqlFragment fragment, ISqlContext context)
    {
        if (fragment is SqlLockFragment) return string.Empty;

        if (fragment is SqlMultiTableDeleteFragment delete)
        {
            var targetDecl = delete.Target.ToSql(context).Trim();
            var fromClause = delete.FromClause.ToSql(context).Trim();
            var whereClause = delete.WhereClause?.ToSql(context).Trim() ?? "1=1";
            var indent = new string(' ', context.Options.Value.IndentSize);

            return $"DELETE FROM {targetDecl}{Environment.NewLine}WHERE EXISTS ({Environment.NewLine}{indent}SELECT 1{Environment.NewLine}{indent}FROM {fromClause}{Environment.NewLine}{indent}WHERE {whereClause}{Environment.NewLine})";
        }

        return base.RenderFragment(fragment, context);
    }

    /// <inheritdoc />
    protected override string RenderSelectInto(SqlSelectIntoFragment fragment, ISqlContext context)
    {
        string target = fragment.TargetTable switch
        {
            string s => QuoteIdentifier(s),
            SqlSegment paramSeg => SqlSegmentRenderer.Instance.Render(context, paramSeg, 0, [paramSeg]) ?? "",
            ISqlFragment frag => frag.ToSql(context),
            _ => fragment.TargetTable.ToString()!
        };

        var vsb = new System.Text.StringBuilder();
        vsb.AppendLine($"CREATE TABLE {target} AS");
        
        for (int i = 0; i < fragment.SourceSegments.Count; i++)
        {
            vsb.Append(SqlSegmentRenderer.Instance.Render(context, fragment.SourceSegments[i], i, fragment.SourceSegments));
        }

        return vsb.ToString();
    }
}
using System.Collections.Frozen;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects.PostgreSql;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects;

/// <summary>
/// The PostgreSQL dialect: <c>@pN</c>-style named parameters for Npgsql compatibility, double-quote identifiers,
/// and dialect-specific rendering for row locking, multi-table DELETE (USING), and SELECT INTO.
/// </summary>
[SqlDialect(
    OpenQuote = _openQuote,
    CloseQuote = _closeQuote,
    SupportedFeatures = [
        SqlFeature.ForUpdate, SqlFeature.ForShare, SqlFeature.Returning, SqlFeature.OnConflict,
        SqlFeature.SelectInto, SqlFeature.MultiTableDelete, SqlFeature.MultiTableUpdate,
        SqlFeature.DeleteAs, SqlFeature.UpdateAs, SqlFeature.Schemas, SqlFeature.Call,
        SqlFeature.TrailingStatementSemicolon, SqlFeature.UntypedSelectParameters, SqlFeature.MultiRowInsertValues,
        SqlFeature.Intersect, SqlFeature.Except
    ])]
public class PostgreSqlDialect : SqlDialectBase
{
    private const string _openQuote = "\"";
    private const string _closeQuote = "\"";

    /// <inheritdoc />
    public override SqlDialectKind Kind => SqlDialectKind.PostgreSql;

    /// <inheritdoc />
    public override string OpenQuote => _openQuote;

    /// <inheritdoc />
    public override string CloseQuote => _closeQuote;

    private static readonly string[] PostgresSymbols = ["->>", "->", "@>", "<@"];

    private static readonly FrozenSet<SqlFeature> _supportedFeatures = FrozenSet.ToFrozenSet(
        [
            SqlFeature.ForUpdate,
            SqlFeature.ForShare,
            SqlFeature.Returning,
            SqlFeature.OnConflict,
            SqlFeature.SelectInto,
            SqlFeature.MultiTableDelete,
            SqlFeature.MultiTableUpdate,
            SqlFeature.DeleteAs,
            SqlFeature.UpdateAs,
            SqlFeature.Schemas,
            SqlFeature.Call,
            SqlFeature.TrailingStatementSemicolon,
            SqlFeature.UntypedSelectParameters,
            SqlFeature.MultiRowInsertValues,
            SqlFeature.Intersect,
            SqlFeature.Except
        ]);

    /// <inheritdoc />
    public override IReadOnlySet<SqlFeature> SupportedFeatures => _supportedFeatures;

    /// <inheritdoc />
    public override int QueryParametersMaxCount => 65535;

    public override string ParameterPrefix => "@p";

    /// <summary>
    /// Injects the PostgreSQL-specific syntax rewriter into the segment processing pipeline.
    /// </summary>
    public override SqlInterpolOptions GetDefaultOptions()
    {
        var options = base.GetDefaultOptions();
        options.Rewriters.Add(new PostgreSqlSyntaxRewriter());
        return options;
    }

    /// <inheritdoc />
    public override bool IsExpressionContext(string textBeforeParen)
    {
        foreach (var symbol in PostgresSymbols)
        {
            if (textBeforeParen.EndsWith(symbol)) return true;
        }

        return base.IsExpressionContext(textBeforeParen);
    }

    /// <inheritdoc />
    public override string RenderFragment(ISqlFragment fragment, ISqlContext context)
    {
        if (fragment is SqlLockFragment) return string.Empty;

        if (fragment is SqlMultiTableDeleteFragment delete)
        {
            return $"DELETE FROM {delete.Target.ToSql(context).Trim()}{Environment.NewLine}USING {delete.FromClause.ToSql(context).Trim()}" +
                (delete.WhereClause != null ? $"{Environment.NewLine}WHERE {delete.WhereClause.ToSql(context).Trim()}" : "");
        }

        return base.RenderFragment(fragment, context);
    }

    /// <inheritdoc />
    protected override string RenderProcedureCall(SqlProcedureCallFragment fragment, ISqlContext context)
    {
        var proc = fragment.Procedure.ToSql(context).Trim();
        var segs = fragment.Arguments.Segments;
        if (segs.Count == 0)
            return $"CALL {proc}()";

        var renderer = context.Options?.Renderer ?? SqlInterpol.Pipeline.SqlSegmentRenderer.Instance;
        var internalCtx = context as ISqlContextInternal;
        var sb = new System.Text.StringBuilder();

        for (int i = 0; i < segs.Count; i++)
        {
            var seg = segs[i];
            var rendered = renderer.Render(context, seg, i, segs);

            if (seg.Type == SqlSegmentType.Parameter &&
                !string.IsNullOrEmpty(rendered) &&
                internalCtx is not null &&
                internalCtx.TryGetParameter(rendered, out var qp) &&
                qp.Direction == System.Data.ParameterDirection.Output)
            {
                sb.Append("NULL");
            }
            else
            {
                sb.Append(rendered);
            }
        }

        return $"CALL {proc}({sb})";
    }
}
using System.Collections.Frozen;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects.SqlServer;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects;

/// <summary>
/// The SQL Server dialect: bracket identifiers, OFFSET/FETCH paging, WITH (UPDLOCK) row locking,
/// OUTPUT-based RETURNING emulation, and MERGE-based upsert transpilation.
/// </summary>
[SqlDialect(
    OpenQuote = _openQuote,
    CloseQuote = _closeQuote,
    SupportedFeatures = [
        SqlFeature.ForUpdate, SqlFeature.ForShare, SqlFeature.Returning, SqlFeature.OnConflict,
        SqlFeature.SelectInto, SqlFeature.MultiTableDelete, SqlFeature.MultiTableUpdate,
        SqlFeature.DeleteAs, SqlFeature.UpdateAs, SqlFeature.Schemas,
        SqlFeature.TrailingStatementSemicolon, SqlFeature.UntypedSelectParameters, SqlFeature.MultiRowInsertValues,
        SqlFeature.UpdatableCtes, SqlFeature.Intersect, SqlFeature.Except
    ])]
public class SqlServerDialect : SqlDialectBase
{
    private const string _openQuote = "[";
    private const string _closeQuote = "]";

    /// <inheritdoc />
    public override SqlDialectKind Kind => SqlDialectKind.SqlServer;
    
    /// <inheritdoc />
    public override string OpenQuote => _openQuote;
    
    /// <inheritdoc />
    public override string CloseQuote => _closeQuote;
    
    /// <inheritdoc />
    public override string ParameterPrefix => "@p";
    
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
            SqlFeature.TrailingStatementSemicolon,
            SqlFeature.UntypedSelectParameters,
            SqlFeature.MultiRowInsertValues,
            SqlFeature.UpdatableCtes,
            SqlFeature.Intersect,
            SqlFeature.Except
        ]);

    /// <inheritdoc />
    public override IReadOnlySet<SqlFeature> SupportedFeatures => _supportedFeatures;
    
    /// <inheritdoc />
    public override int QueryParametersMaxCount => 2099;

    /// <summary>
    /// Injects the SQL Server-specific syntax rewriter into the segment processing pipeline.
    /// The underlying <see cref="SqlRewriterCollection"/> automatically guarantees it is only added once.
    /// </summary>
    public override SqlInterpolOptions GetDefaultOptions()
    {
        var options = base.GetDefaultOptions();
        options.Rewriters.Add(new SqlServerSyntaxRewriter());
        return options;
    }

    /// <inheritdoc />
    public override string RenderFragment(ISqlFragment fragment, ISqlContext context)
    {
        return fragment switch
        {
            SqlLockFragment { Mode: SqlLockMode.Update } => " WITH (UPDLOCK)",
            SqlLockFragment { Mode: SqlLockMode.Share }  => " WITH (ROWLOCK, HOLDLOCK)",
            SqlLockFragment { Mode: SqlLockMode.NoLock } => " WITH (NOLOCK)",
            SqlPagingFragment p => $"OFFSET {p.Offset} ROWS FETCH NEXT {p.Limit} ROWS ONLY",
            _ => base.RenderFragment(fragment, context)
        };
    }

    /// <inheritdoc />
    protected override string RenderMultiTableDelete(SqlMultiTableDeleteFragment delete, ISqlContext context)
    {
        string targetSql = delete.Target.ToSql(context).Trim();

        if (delete.Target is SqlSegmentCollectionFragment coll)
        {
            foreach (var seg in coll.Segments)
            {
                if (seg.Type == SqlSegmentType.Reference && seg.Value is ISqlEntityBase e)
                {
                    targetSql = !string.IsNullOrEmpty(e.Reference.Alias) 
                        ? QuoteIdentifier(e.Reference.Alias)
                        : e.ToSql(context, SqlRenderMode.BaseName);
                    break;
                }
            }
        }

        var sql = $"DELETE FROM {targetSql}";
        if (delete.FromClause != null) sql += $"{Environment.NewLine}FROM {delete.FromClause.ToSql(context).Trim()}";
        if (delete.WhereClause != null) sql += $"{Environment.NewLine}WHERE {delete.WhereClause.ToSql(context).Trim()}";
            
        return sql;
    }

    /// <inheritdoc />
    protected override string RenderDeleteAs(SqlDeleteAsFragment fragment, ISqlContext context)
    {
        string alias = QuoteIdentifier(fragment.Target.Reference.Alias ?? "tgt");
        string baseName = fragment.Target.ToSql(context, SqlRenderMode.BaseName);
        
        // FIX: Appended ' AS {alias}' to correctly alias the table in the FROM clause
        return $"DELETE {alias} FROM {baseName} AS {alias}";
    }

    /// <inheritdoc />
    protected override string RenderProcedureCall(SqlProcedureCallFragment fragment, ISqlContext context)
    {
        var proc = fragment.Procedure.ToSql(context).Trim();
        var args = RenderProcedureArguments(fragment.Arguments, context);
        return string.IsNullOrEmpty(args) ? $"EXEC {proc}" : $"EXEC {proc} {args}";
    }

    private static string RenderProcedureArguments(SqlSegmentCollectionFragment arguments, ISqlContext context)
    {
        var segs = arguments.Segments;
        if (segs.Count == 0) return string.Empty;

        var renderer = context.Options?.Renderer ?? SqlInterpol.Pipeline.SqlSegmentRenderer.Instance;
        var internalCtx = context as ISqlContextInternal;
        var sb = new System.Text.StringBuilder();

        for (int i = 0; i < segs.Count; i++)
        {
            var seg = segs[i];
            var rendered = renderer.Render(context, seg, i, segs);
            sb.Append(rendered);

            if (seg.Type == SqlSegmentType.Parameter &&
                !string.IsNullOrEmpty(rendered) &&
                internalCtx is not null &&
                internalCtx.TryGetParameter(rendered, out var qp) &&
                qp.IsOutput &&
                !HasExplicitOutputModifier(segs, i + 1))
            {
                sb.Append(" OUTPUT");
            }
        }

        return sb.ToString().Trim();
    }

    private static bool HasExplicitOutputModifier(IReadOnlyList<SqlSegment> segments, int startIndex)
    {
        for (int i = startIndex; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Type != SqlSegmentType.Literal && seg.Type != SqlSegmentType.Raw)
                return false;

            if (seg.Value is not string text)
                return false;

            var trimmed = text.AsSpan().TrimStart();
            if (trimmed.IsEmpty)
                continue;

            return StartsWithWord(trimmed, "OUTPUT") || StartsWithWord(trimmed, "OUT");
        }
        return false;
    }

    private static bool StartsWithWord(ReadOnlySpan<char> span, string word) =>
        span.StartsWith(word, StringComparison.OrdinalIgnoreCase) &&
        (span.Length == word.Length || (!char.IsLetterOrDigit(span[word.Length]) && span[word.Length] != '_'));

    /// <inheritdoc />
    public override void ValidateOutputParameter(in SqlQueryParameter parameter)
    {
        var underlying = Nullable.GetUnderlyingType(parameter.ClrType) ?? parameter.ClrType;
        if (underlying == typeof(decimal) && !parameter.Precision.HasValue)
        {
            throw new InvalidOperationException(
                $"Output parameter '{parameter.Name}' of type decimal requires explicit Precision and Scale. " +
                "SQL Server defaults to decimal(18,0) which silently truncates decimal places. " +
                "Use db.ParameterOut<decimal>(precision: 29, scale: 4) or appropriate values.");
        }

        if ((underlying == typeof(string) || underlying == typeof(byte[])) && !parameter.Size.HasValue)
        {
            throw new InvalidOperationException(
                $"Output parameter '{parameter.Name}' of type {underlying.Name} requires an explicit Size. " +
                "Use db.ParameterOut<string>(size: -1) for NVARCHAR(MAX) or a positive value.");
        }
    }
}
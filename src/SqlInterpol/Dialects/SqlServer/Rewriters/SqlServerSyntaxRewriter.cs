using SqlInterpol.Configuration;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.SqlServer;

/// <summary>
/// A structural rewriter for SQL Server that transpiles Boolean/concatenation operators,
/// repositions locking hints (WITH (UPDLOCK, etc.)), emulates RETURNING with OUTPUT inserted.*,
/// transforms standard upserts into MERGE statements, and handles OFFSET/FETCH paging.
/// </summary>
public class SqlServerSyntaxRewriter : SqlSyntaxRewriterBase
{
    /// <inheritdoc />
    protected override string TranspileTrueKeyword(string value) => "1";
    
    /// <inheritdoc />
    protected override string TranspileFalseKeyword(string value) => "0";
    
    /// <inheritdoc />
    protected override string TranspileConcatOperator(string value) => "+";

    /// <inheritdoc />
    protected override string ProcessLiteral(string literal)
    {
        if (literal.Contains("WITH RECURSIVE", StringComparison.OrdinalIgnoreCase)) 
            return SqlLexicalHelper.ReplaceKeyword(literal, "WITH RECURSIVE", "WITH");

        // MySQL-specific upsert syntax — SQL Server uses MERGE instead.
        if (literal.Contains("ON DUPLICATE KEY", StringComparison.OrdinalIgnoreCase))
            throw new SqlDialectException(SqlDialectKind.SqlServer.ToString(), "ON DUPLICATE KEY UPDATE");

        return literal;
    }

    /// <inheritdoc />
    protected override bool TryRewriteLock(SqlLockFragment lockFrag, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        string hint = lockFrag.Mode switch
        {
            SqlLockMode.Update => " WITH (UPDLOCK)",
            SqlLockMode.Share => " WITH (ROWLOCK, HOLDLOCK)",
            SqlLockMode.NoLock => " WITH (NOLOCK)",
            _ => ""
        };

        if (string.IsNullOrEmpty(hint))
            return false;

        int lastTableReferenceIndex = rewritten.FindLastIndex(s => s.Type == SqlSegmentType.Reference && s.Value is ISqlEntityBase);
        if (lastTableReferenceIndex > -1)
        {
            TrimTrailingLockWhitespace(rewritten);
            rewritten.Insert(lastTableReferenceIndex + 1, new SqlSegment(SqlSegmentType.Literal, hint));
            return true;
        }

        int lastFromIndex = rewritten.FindLastIndex(s => s.HasTag(SqlSegmentTag.FromKeyword));
        if (lastFromIndex > -1)
        {
            TrimTrailingLockWhitespace(rewritten);

            int postFromIndex = -1;
            for (int k = lastFromIndex + 1; k < rewritten.Count; k++)
            {
                if (rewritten[k].HasTag(SqlSegmentTag.WhereKeyword) || rewritten[k].HasTag(SqlSegmentTag.Paging))
                {
                    postFromIndex = k;
                    break;
                }
            }

            if (postFromIndex < 0)
            {
                rewritten.Add(new SqlSegment(SqlSegmentType.Literal, hint));
                return true;
            }

            int insertIdx = postFromIndex;
            while (insertIdx > lastFromIndex + 1 &&
                   rewritten[insertIdx - 1].Type == SqlSegmentType.Literal &&
                   rewritten[insertIdx - 1].Value is string ws &&
                   string.IsNullOrWhiteSpace(ws))
            {
                insertIdx--;
            }

            if (insertIdx > lastFromIndex + 1 &&
                rewritten[insertIdx - 1].Type == SqlSegmentType.Literal &&
                rewritten[insertIdx - 1].Value is string prevLit)
            {
                var trimmedPrev = prevLit.TrimEnd();
                if (trimmedPrev.Length > 0 && trimmedPrev.Length < prevLit.Length)
                {
                    string trailingWs = prevLit[trimmedPrev.Length..];
                    rewritten[insertIdx - 1] = new SqlSegment(SqlSegmentType.Literal, trimmedPrev, rewritten[insertIdx - 1].RenderMode, rewritten[insertIdx - 1].Tags);
                    rewritten.Insert(insertIdx, new SqlSegment(SqlSegmentType.Literal, hint));
                    rewritten.Insert(insertIdx + 1, new SqlSegment(SqlSegmentType.Literal, trailingWs));
                    return true;
                }
            }

            rewritten.Insert(insertIdx, new SqlSegment(SqlSegmentType.Literal, hint));
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    protected override bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ISqlContext context) =>
        TryRewriteMergeUpsert(segment, segments, rewritten, ref i, context, static model => new SqlServerMergeFragment(model));

    /// <inheritdoc />
    protected override bool TryRewriteReturning(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        if (!segment.HasTag(SqlSegmentTag.ReturningKeyword)) return false;

        var projections = new List<ISqlProjection>();
        int lookaheadOffset = 1;

        while (i + lookaheadOffset < segments.Count)
        {
            var nextSeg = segments[i + lookaheadOffset];
            if (nextSeg.Value is ISqlProjection proj) { projections.Add(proj); lookaheadOffset++; }
            else if (nextSeg.Type == SqlSegmentType.Literal && nextSeg.Value is string s && string.IsNullOrWhiteSpace(s.Replace(",", ""))) lookaheadOffset++;
            else break; 
        }

        if (i + lookaheadOffset < segments.Count && segments[i + lookaheadOffset].HasTag(SqlSegmentTag.ReturningIntoKeyword))
            return false;

        if (projections.Count > 0)
        {
            for (int j = rewritten.Count - 1; j >= 0; j--)
            {
                if (rewritten[j].Value is SqlInsertValuesFragment insertFrag)
                {
                    rewritten[j] = new SqlSegment(SqlSegmentType.Raw, new SqlServerInsertValuesFragment(insertFrag, projections));
                    
                    for (int k = rewritten.Count - 1; k > j; k--)
                    {
                        if (rewritten[k].Type == SqlSegmentType.Literal && string.IsNullOrWhiteSpace(rewritten[k].Value as string)) rewritten.RemoveAt(k);
                        else break;
                    }

                    if (segment.Value is string text)
                    {
                        int index = text.LastIndexOf(SqlKeyword.Returning.Value, StringComparison.OrdinalIgnoreCase);
                        if (index > 0) 
                        {
                            var precedingText = text[..index].TrimEnd();
                            if (precedingText.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, precedingText));
                        }
                    }
                    i += (lookaheadOffset - 1); 
                    return true;
                }
            }
        }
        return false;
    }

    /// <inheritdoc />
    protected override bool TryRewritePaging(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        if (!segment.HasTag(SqlSegmentTag.Paging) ||
            !SqlRewriterHelpers.TryExtractPagingNodes(segments, i, out var limitNode, out var offsetNode, out bool hasOffset, out int nextIndex, out string trailingText))
        {
            return false;
        }

        if (segment.Value is string textPaging)
        {
            int index = textPaging.LastIndexOf(SqlKeyword.Limit.Value, StringComparison.OrdinalIgnoreCase);
            if (index > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, textPaging[..index]));
        }

        if (!hasOffset && TryInjectSqlServerTop(rewritten, limitNode))
        {
            TrimTrailingPagingWhitespace(rewritten);
            if (!string.IsNullOrEmpty(trailingText))
            {
                string trimmedTrailing = trailingText.TrimStart();
                string prefix = trimmedTrailing.StartsWith(';') ? string.Empty : " ";
                rewritten.Add(new SqlSegment(SqlSegmentType.Literal, prefix + trimmedTrailing));
            }

            i = nextIndex;
            return true;
        }

        rewritten.Add(new SqlSegment(SqlSegmentType.Literal, $"{SqlKeyword.Offset.Value} "));
        rewritten.Add(offsetNode ?? new SqlSegment(SqlSegmentType.Raw, new SqlRawFragment("0")));
        rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " ROWS FETCH NEXT "));
        rewritten.Add(limitNode);
        rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " ROWS ONLY"));

        if (!string.IsNullOrEmpty(trailingText))
        {
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " " + trailingText.TrimStart()));
        }

        i = nextIndex;
        return true;
    }

    private static bool TryInjectSqlServerTop(List<SqlSegment> rewritten, SqlSegment limitNode)
    {
        for (int k = 0; k < rewritten.Count; k++)
        {
            var s = rewritten[k];
            if (s.Value is SqlSetOperationFragment ||
                s.HasTag(SqlSegmentTag.UnionKeyword) ||
                s.HasTag(SqlSegmentTag.UnionAllKeyword) ||
                s.HasTag(SqlSegmentTag.IntersectKeyword) ||
                s.HasTag(SqlSegmentTag.ExceptKeyword))
            {
                return false;
            }
        }

        for (int k = rewritten.Count - 1; k >= 0; k--)
        {
            var s = rewritten[k];
            if (s.HasTag(SqlSegmentTag.SelectDistinctKeyword) || s.HasTag(SqlSegmentTag.SelectKeyword))
            {
                rewritten.Insert(k + 1, new SqlSegment(SqlSegmentType.Literal, " TOP ("));
                rewritten.Insert(k + 2, limitNode);
                rewritten.Insert(k + 3, new SqlSegment(SqlSegmentType.Literal, ")"));
                return true;
            }

            if (s.Value is SqlSelectFragment selectFrag)
            {
                rewritten[k] = new SqlSegment(SqlSegmentType.Literal, selectFrag.Keyword + " TOP (");
                rewritten.Insert(k + 1, limitNode);
                rewritten.Insert(k + 2, new SqlSegment(SqlSegmentType.Raw, selectFrag.CreatePostTopColumnsFragment()));
                return true;
            }
        }

        return false;
    }

    private static void TrimTrailingPagingWhitespace(List<SqlSegment> list)
    {
        while (list.Count > 0)
        {
            var last = list[^1];
            if (last.Type == SqlSegmentType.Literal && last.Value is string s)
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    list.RemoveAt(list.Count - 1);
                    continue;
                }

                var trimmed = s.TrimEnd();
                if (trimmed.Length != s.Length)
                {
                    list[^1] = new SqlSegment(SqlSegmentType.Literal, trimmed, last.RenderMode, last.Tags);
                }
            }
            break;
        }
    }

    /// <inheritdoc />
    protected override SqlMultiTableUpdateFragment? CreateMultiTableUpdate(SqlUpdateAsFragment upAsFrag, SqlSetFragment setFrag, List<SqlSegment> rewritten, int whereKeywordIdx, ISqlContext context)
    {
        var targetEntity = upAsFrag.Target;
        string quotedAlias = context.Dialect.QuoteIdentifier(targetEntity.Reference.Alias ?? "tgt");
        var targetFrag = new SqlRawFragment(quotedAlias);
        
        var fromFrag = new SqlSegmentCollectionFragment([
            new SqlSegment(SqlSegmentType.Reference, targetEntity, SqlRenderMode.BaseName),
            new SqlSegment(SqlSegmentType.Literal, " AS "),
            new SqlSegment(SqlSegmentType.Raw, targetFrag)
        ]);

        SqlSegmentCollectionFragment? whereClause = null;
        if (whereKeywordIdx > -1) whereClause = new SqlSegmentCollectionFragment(rewritten.Skip(whereKeywordIdx + 1).ToList());

        return new SqlMultiTableUpdateFragment(targetFrag, setFrag, fromFrag, whereClause);
    }
}
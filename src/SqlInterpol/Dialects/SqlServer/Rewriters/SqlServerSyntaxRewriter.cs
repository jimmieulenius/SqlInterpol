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
        int lastTableReferenceIndex = rewritten.FindLastIndex(s => s.Type == SqlSegmentType.Reference && s.Value is ISqlEntityBase);

        if (lastTableReferenceIndex > -1)
        {
            string hint = lockFrag.Mode switch
            {
                SqlLockMode.Update => " WITH (UPDLOCK)",
                SqlLockMode.Share => " WITH (ROWLOCK, HOLDLOCK)",
                SqlLockMode.NoLock => " WITH (NOLOCK)",
                _ => ""
            };

            if (!string.IsNullOrEmpty(hint))
            {
                for (int k = rewritten.Count - 1; k > lastTableReferenceIndex; k--)
                {
                    if (rewritten[k].Type == SqlSegmentType.Literal && string.IsNullOrWhiteSpace(rewritten[k].Value as string)) rewritten.RemoveAt(k);
                }
                rewritten.Insert(lastTableReferenceIndex + 1, new SqlSegment(SqlSegmentType.Literal, hint));
            }
            return true;
        }
        return false;
    }

    /// <inheritdoc />
    protected override bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        bool isOnConflict = segment.HasTag(SqlSegmentTag.OnConflictKeyword) || 
            (segment.Type == SqlSegmentType.Literal && segment.Value is string s1 && SqlRewriterHelpers.ContainsKeyword(s1, SqlKeyword.OnConflict.Value));

        if (!isOnConflict) return false;

        ISqlEntityBase? targetTable = null;
        SqlInsertValuesFragment? insertFrag = null;
        int tableIndex = -1;

        for (int j = rewritten.Count - 1; j >= 0; j--)
        {
            if (rewritten[j].Value is SqlInsertValuesFragment ins && insertFrag == null) insertFrag = ins;
            else if (rewritten[j].Value is ISqlEntityBase t && targetTable == null) { targetTable = t; tableIndex = j; }
        }

        var conflictCols = new List<ISqlProjection>();
        SqlSetFragment? setFrag = null;
        int lookahead = 1;

        while (i + lookahead < segments.Count)
        {
            var next = segments[i + lookahead];
            if (next.Value is SqlColumnReferenceBase colRefBase) conflictCols.Add(new SqlUnqualifiedColumn(colRefBase.ColumnName));
            else if (next.Value is ISqlProjection p) conflictCols.Add(p);
            else if (next.Value is SqlSetFragment sf) { setFrag = sf; lookahead++; break; }
            lookahead++;
        }

        if (tableIndex > -1 && targetTable != null && insertFrag != null && conflictCols.Count > 0 && setFrag != null)
        {
            int insertKeywordIndex = tableIndex > 0 ? tableIndex - 1 : 0;
            for (int k = tableIndex; k >= 0; k--)
            {
                if (rewritten[k].Type == SqlSegmentType.Literal && (rewritten[k].Value as string)?.IndexOf(SqlKeyword.Insert.Value, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    insertKeywordIndex = k;
                    break;
                }
            }

            rewritten.RemoveRange(insertKeywordIndex, rewritten.Count - insertKeywordIndex);
            rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlServerMergeFragment(targetTable, insertFrag, conflictCols, setFrag)));
            i += (lookahead - 1); 
            return true;
        }

        // ON CONFLICT without a DO UPDATE SET clause (e.g. DO NOTHING) cannot be emulated by MERGE.
        // SQL Server MERGE always requires a matched action; any other ON CONFLICT pattern is unsupported.
        if (setFrag == null)
        {
            throw new SqlDialectException(SqlDialectKind.SqlServer.ToString(), "ON CONFLICT DO NOTHING");
        }

        return false;
    }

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
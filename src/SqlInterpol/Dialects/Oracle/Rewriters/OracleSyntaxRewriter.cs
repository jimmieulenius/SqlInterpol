using System.Data;
using SqlInterpol.Configuration;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.Oracle;

/// <summary>
/// A structural rewriter that transforms EXCEPT to MINUS, handles recursive CTE syntax, 
/// strips invalid AS aliases recursively, transpiles LIMIT/OFFSET paging, safely repositions deferred locks,
/// synthesizes Oracle <c>RETURNING ... INTO</c> output bind variables, and transpiles Boolean keywords (TRUE/FALSE to 1/0).
/// </summary>
public class OracleSyntaxRewriter : SqlSyntaxRewriterBase
{
    private const int DefaultOracleOutputBufferSize = 4000;

    // Activates the alias dropping routine in the base class!
    protected override bool DropTableAliasAsKeyword => true;
    protected override string TranspileTrueKeyword(string value) => "1";
    protected override string TranspileFalseKeyword(string value) => "0";

    protected override SqlSegment ProcessRecursiveSegments(SqlSegment segment, ISqlContext context)
    {
        if (segment.Value is SqlUpdateSubqueryFragment updateSubquery && updateSubquery.Subquery is SqlNestedQueryFragment subNested)
        {
            var rewrittenInner = Rewrite(subNested.Segments.ToList(), context).ToList();
            var newNested = new SqlNestedQueryFragment(rewrittenInner, subNested.Reference) { ExcludeParentheses = subNested.ExcludeParentheses };
            return new SqlSegment(segment.Type, new SqlUpdateSubqueryFragment(newNested, updateSubquery.Alias, updateSubquery.SetClause, updateSubquery.WhereClause), segment.RenderMode, segment.Tags);
        }
        if (segment.Value is SqlUpdateCteFragment updateCte && updateCte.Subquery is SqlNestedQueryFragment cteNested)
        {
            var rewrittenInner = Rewrite(cteNested.Segments.ToList(), context).ToList();
            var newNested = new SqlNestedQueryFragment(rewrittenInner, cteNested.Reference) { ExcludeParentheses = cteNested.ExcludeParentheses };
            return new SqlSegment(segment.Type, new SqlUpdateCteFragment(updateCte.Alias, newNested, updateCte.SetClause, updateCte.WhereClause), segment.RenderMode, segment.Tags);
        }
        if (segment.Value is SqlNestedQueryFragment nestedQuery)
        {
            var rewrittenInner = Rewrite(nestedQuery.Segments.ToList(), context).ToList();
            var newNestedFragment = new SqlNestedQueryFragment(rewrittenInner, nestedQuery.Reference) { ExcludeParentheses = nestedQuery.ExcludeParentheses };
            return new SqlSegment(segment.Type, newNestedFragment, segment.RenderMode, segment.Tags);
        }
        return segment;
    }

    protected override string ProcessLiteral(string literal)
    {
        var newValue = literal;
        if (newValue.Contains("WITH RECURSIVE", StringComparison.OrdinalIgnoreCase)) newValue = SqlLexicalHelper.ReplaceKeyword(newValue, "WITH RECURSIVE", "WITH");
        if (newValue.Contains(SqlKeyword.Except.Value, StringComparison.OrdinalIgnoreCase)) newValue = SqlLexicalHelper.ReplaceKeyword(newValue, SqlKeyword.Except.Value, "MINUS");
        return newValue;
    }

    protected override bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ISqlContext context) =>
        TryRewriteMergeUpsert(segment, segments, rewritten, ref i, context, static model => new OracleMergeFragment(model));

    protected override bool TryRewriteLock(SqlLockFragment lockFrag, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ref SqlLockMode? deferredLock)
    {
        if (lockFrag.Mode == SqlLockMode.Update)
        {
            TrimTrailingLockWhitespace(rewritten);
            deferredLock = lockFrag.Mode;
            return true;
        }
        return false;
    }

    protected override bool TryRewriteReturning(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        if (!segment.HasTag(SqlSegmentTag.ReturningKeyword))
            return false;

        // Collect all segments belonging to this RETURNING clause up to a statement terminator ';' or end.
        var clauseSegments = new List<SqlSegment>();
        string? trailingAfterSemicolon = null;
        int endIndex = i;

        // Check if the RETURNING literal itself carries inline column text (e.g. "RETURNING \"Id\"").
        SqlSegment keywordSegment = segment;
        if (segment.Type == SqlSegmentType.Literal && segment.Value is string retText)
        {
            int kwIdx = retText.LastIndexOf(SqlKeyword.Returning.Value, StringComparison.OrdinalIgnoreCase);
            if (kwIdx >= 0)
            {
                int afterKw = kwIdx + SqlKeyword.Returning.Value.Length;
                if (afterKw < retText.Length)
                {
                    string remainder = retText[afterKw..];
                    if (!string.IsNullOrWhiteSpace(remainder))
                    {
                        int leadingWs = 0;
                        while (leadingWs < remainder.Length && char.IsWhiteSpace(remainder[leadingWs])) leadingWs++;
                        keywordSegment = new SqlSegment(
                            SqlSegmentType.Literal,
                            retText[..(afterKw + leadingWs)],
                            segment.RenderMode,
                            segment.Tags);

                        string inlineExpr = remainder[leadingWs..];
                        int semiIdx = inlineExpr.IndexOf(';');
                        if (semiIdx >= 0)
                        {
                            trailingAfterSemicolon = inlineExpr[semiIdx..];
                            inlineExpr = inlineExpr[..semiIdx];
                            if (!string.IsNullOrWhiteSpace(inlineExpr))
                                clauseSegments.Add(new SqlSegment(SqlSegmentType.Literal, inlineExpr));
                            goto InspectClause;
                        }

                        clauseSegments.Add(new SqlSegment(SqlSegmentType.Literal, inlineExpr));
                    }
                }
            }
        }

        for (int j = i + 1; j < segments.Count; j++)
        {
            var next = segments[j];
            if (next.Type == SqlSegmentType.Literal && next.Value is string lit)
            {
                int semiIdx = lit.IndexOf(';');
                if (semiIdx >= 0)
                {
                    string beforeSemi = lit[..semiIdx];
                    trailingAfterSemicolon = lit[semiIdx..];
                    if (beforeSemi.Length > 0)
                        clauseSegments.Add(new SqlSegment(SqlSegmentType.Literal, beforeSemi, next.RenderMode, next.Tags));
                    endIndex = j;
                    break;
                }
            }

            clauseSegments.Add(next);
            endIndex = j;
        }

    InspectClause:
        if (clauseSegments.Count == 0)
            return false;

        // Bypass if the user already wrote an explicit INTO clause or bound an output parameter manually.
        for (int k = 0; k < clauseSegments.Count; k++)
        {
            var s = clauseSegments[k];
            if (s.Type == SqlSegmentType.Literal && s.Value is string sLit &&
                SqlRewriterHelpers.ContainsKeyword(sLit, SqlKeyword.Into.Value))
            {
                return false;
            }

            if (s.Metadata?.Direction is ParameterDirection.Output or ParameterDirection.InputOutput)
            {
                return false;
            }
        }

        // Trim trailing whitespace from the final literal segment before emitting " INTO ".
        string? trailingWhitespace = null;
        if (clauseSegments.Count > 0 &&
            clauseSegments[^1].Type == SqlSegmentType.Literal &&
            clauseSegments[^1].Value is string lastLit)
        {
            string trimmedEnd = lastLit.TrimEnd();
            if (trimmedEnd.Length < lastLit.Length)
            {
                trailingWhitespace = lastLit[trimmedEnd.Length..];
                if (trimmedEnd.Length == 0)
                    clauseSegments.RemoveAt(clauseSegments.Count - 1);
                else
                    clauseSegments[^1] = new SqlSegment(SqlSegmentType.Literal, trimmedEnd, clauseSegments[^1].RenderMode, clauseSegments[^1].Tags);
            }
        }

        if (!IsEligibleForReturningInto(rewritten, out var unsupportedFeature))
            throw new SqlDialectException(SqlDialectKind.Oracle.ToString(), unsupportedFeature);

        var returnColumns = ExtractReturningColumns(clauseSegments);
        if (returnColumns.Count == 0)
            return false;

        rewritten.Add(keywordSegment);
        for (int k = 0; k < clauseSegments.Count; k++)
            rewritten.Add(clauseSegments[k]);

        rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " INTO "));

        for (int k = 0; k < returnColumns.Count; k++)
        {
            if (k > 0)
                rewritten.Add(new SqlSegment(SqlSegmentType.Literal, ", "));

            var (sourceColumn, clrType) = returnColumns[k];
            var underlying = Nullable.GetUnderlyingType(clrType) ?? clrType;
            int? bufferSize = underlying == typeof(string) || underlying == typeof(byte[])
                ? DefaultOracleOutputBufferSize
                : null;

            rewritten.Add(new SqlSegment(SqlSegmentType.Parameter, null)
            {
                ClrType = clrType,
                Metadata = new SqlQueryParameterMetadata
                {
                    Direction = ParameterDirection.Output,
                    Size = bufferSize,
                    SourceColumn = sourceColumn
                }
            });
        }

        if (!string.IsNullOrEmpty(trailingAfterSemicolon))
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, trailingAfterSemicolon));
        else if (!string.IsNullOrEmpty(trailingWhitespace))
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, trailingWhitespace));

        i = endIndex;
        return true;
    }

    private static bool IsEligibleForReturningInto(List<SqlSegment> rewritten, out string unsupportedFeature)
    {
        int stmtStart = 0;
        for (int j = rewritten.Count - 1; j >= 0; j--)
        {
            if (rewritten[j].Type == SqlSegmentType.Literal && rewritten[j].Value is string semiLit)
            {
                int semiIdx = semiLit.LastIndexOf(';');
                if (semiIdx >= 0)
                {
                    stmtStart = string.IsNullOrWhiteSpace(semiLit[(semiIdx + 1)..]) ? j + 1 : j;
                    break;
                }
            }
        }

        bool hasInsert = false;
        bool hasTopLevelSelect = false;
        SqlInsertValuesFragment? insertValuesFrag = null;
        int valuesKeywordIdx = -1;

        for (int j = stmtStart; j < rewritten.Count; j++)
        {
            var seg = rewritten[j];

            if (seg.HasTag(SqlSegmentTag.UpdateKeyword) ||
                seg.Value is SqlMultiTableUpdateFragment or SqlUpdateSubqueryFragment or SqlUpdateCteFragment or SqlUpdateAsFragment)
            {
                unsupportedFeature = "UPDATE ... RETURNING";
                return false;
            }

            if (seg.HasTag(SqlSegmentTag.DeleteKeyword) ||
                seg.Value is SqlMultiTableDeleteFragment or SqlDeleteAsFragment)
            {
                unsupportedFeature = "DELETE ... RETURNING";
                return false;
            }

            if (seg.HasTag(SqlSegmentTag.InsertKeyword))
                hasInsert = true;

            if (seg.HasTag(SqlSegmentTag.SelectKeyword) ||
                seg.HasTag(SqlSegmentTag.SelectDistinctKeyword) ||
                seg.Value is SqlSelectFragment)
            {
                hasTopLevelSelect = true;
            }

            if (seg.Value is SqlInsertValuesFragment ivf)
                insertValuesFrag = ivf;

            if (seg.HasTag(SqlSegmentTag.InsertValuesKeyword))
                valuesKeywordIdx = j;
        }

        if (!hasInsert)
        {
            unsupportedFeature = "RETURNING";
            return false;
        }

        if (hasTopLevelSelect)
        {
            unsupportedFeature = "INSERT ... SELECT ... RETURNING";
            return false;
        }

        if (insertValuesFrag is not null)
        {
            if (insertValuesFrag.Assignments.Count != 1)
            {
                unsupportedFeature = "multi-row INSERT ... RETURNING";
                return false;
            }

            unsupportedFeature = string.Empty;
            return true;
        }

        if (valuesKeywordIdx < 0)
        {
            unsupportedFeature = "INSERT ... RETURNING";
            return false;
        }

        int depth = 0;
        int tupleCount = 0;
        bool inSingleQuote = false;

        for (int j = valuesKeywordIdx + 1; j < rewritten.Count; j++)
        {
            var seg = rewritten[j];
            if (seg.Type != SqlSegmentType.Literal || seg.Value is not string text)
                continue;

            for (int c = 0; c < text.Length; c++)
            {
                char ch = text[c];
                if (inSingleQuote)
                {
                    if (ch == '\'')
                    {
                        if (c + 1 < text.Length && text[c + 1] == '\'') c++;
                        else inSingleQuote = false;
                    }
                    continue;
                }

                if (ch == '\'')
                {
                    inSingleQuote = true;
                    continue;
                }

                if (ch == '(')
                {
                    if (depth == 0)
                    {
                        tupleCount++;
                        if (tupleCount > 1)
                        {
                            unsupportedFeature = "multi-row INSERT ... RETURNING";
                            return false;
                        }
                    }
                    depth++;
                }
                else if (ch == ')' && depth > 0)
                {
                    depth--;
                }
                else if (ch == ',' && depth == 0 && tupleCount >= 1)
                {
                    unsupportedFeature = "multi-row INSERT ... RETURNING";
                    return false;
                }
            }
        }

        if (tupleCount != 1 || depth != 0)
        {
            unsupportedFeature = "INSERT ... RETURNING";
            return false;
        }

        unsupportedFeature = string.Empty;
        return true;
    }

    private static List<(string SourceColumn, Type ClrType)> ExtractReturningColumns(List<SqlSegment> clauseSegments)
    {
        var results = new List<(string SourceColumn, Type ClrType)>();
        bool currentSlotResolved = false;
        string? literalBuffer = null;

        void FlushLiteralSlot()
        {
            if (!currentSlotResolved && !string.IsNullOrWhiteSpace(literalBuffer))
            {
                string col = literalBuffer.Trim().Trim('"');
                if (col.Length > 0)
                    results.Add((col, typeof(object)));
            }
            currentSlotResolved = false;
            literalBuffer = null;
        }

        for (int k = 0; k < clauseSegments.Count; k++)
        {
            var seg = clauseSegments[k];

            if (seg.Value is SqlColumnReferenceBase colRef)
            {
                results.Add((colRef.ColumnName, colRef.PropertyType ?? typeof(object)));
                currentSlotResolved = true;
                literalBuffer = null;
            }
            else if (seg.Value is SqlCollectionFragmentBase<ISqlFragment> collectionFrag)
            {
                foreach (var item in collectionFrag.Items)
                {
                    if (item is SqlColumnReferenceBase innerCol)
                        results.Add((innerCol.ColumnName, innerCol.PropertyType ?? typeof(object)));
                }
                currentSlotResolved = true;
                literalBuffer = null;
            }
            else if (seg.Type == SqlSegmentType.Literal && seg.Value is string lit)
            {
                int depth = 0;
                int start = 0;
                for (int c = 0; c < lit.Length; c++)
                {
                    char ch = lit[c];
                    if (ch == '(') depth++;
                    else if (ch == ')' && depth > 0) depth--;
                    else if (ch == ',' && depth == 0)
                    {
                        literalBuffer = (literalBuffer ?? string.Empty) + lit[start..c];
                        FlushLiteralSlot();
                        start = c + 1;
                    }
                }

                if (start < lit.Length)
                    literalBuffer = (literalBuffer ?? string.Empty) + lit[start..];
            }
        }

        FlushLiteralSlot();
        return results;
    }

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

        if (hasOffset)
        {
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "OFFSET "));
            rewritten.Add(offsetNode!);
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " ROWS FETCH NEXT "));
            rewritten.Add(limitNode);
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " ROWS ONLY"));
        }
        else
        {
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "FETCH FIRST "));
            rewritten.Add(limitNode);
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " ROWS ONLY"));
        }

        if (!string.IsNullOrEmpty(trailingText))
        {
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, " " + trailingText.TrimStart()));
        }

        i = nextIndex;
        return true;
    }

    protected override void ApplyDeferredTransforms(List<SqlSegment> rewritten, ISqlContext context, SqlLockMode? deferredLock)
    {
        if (deferredLock == SqlLockMode.Update) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\nFOR UPDATE"));
        base.ApplyDeferredTransforms(rewritten, context, deferredLock);

        if (context.Options.Value.CrossDialectSqlTranspilation)
        {
            StripTrailingStatementSemicolon(rewritten);
        }
    }

    private static void StripTrailingStatementSemicolon(List<SqlSegment> rewritten)
    {
        for (int idx = rewritten.Count - 1; idx >= 0; idx--)
        {
            var seg = rewritten[idx];
            if (seg.Type == SqlSegmentType.Raw && seg.Value is SqlProcedureCallFragment)
                return;

            if ((seg.Type == SqlSegmentType.Literal || seg.Type == SqlSegmentType.Raw) && seg.Value is string text)
            {
                if (string.IsNullOrWhiteSpace(text)) continue;

                var trimmedEnd = text.AsSpan().TrimEnd();
                if (!trimmedEnd.EndsWith(";")) return;

                // Preserve PL/SQL anonymous blocks (BEGIN ... END; / DECLARE ... END;)
                var beforeSemi = trimmedEnd[..^1].TrimEnd();
                if (beforeSemi.Length >= 3 &&
                    beforeSemi[^3..].Equals("END", StringComparison.OrdinalIgnoreCase) &&
                    (beforeSemi.Length == 3 || (!char.IsLetterOrDigit(beforeSemi[^4]) && beforeSemi[^4] != '_')))
                {
                    return;
                }

                int semiPos = trimmedEnd.Length - 1;
                string updated = string.Concat(text.AsSpan(0, semiPos), text.AsSpan(semiPos + 1));
                if (updated.Length == 0)
                {
                    rewritten.RemoveAt(idx);
                }
                else
                {
                    rewritten[idx] = new SqlSegment(seg.Type, updated, seg.RenderMode, seg.Tags);
                }
                return;
            }

            return;
        }
    }
}

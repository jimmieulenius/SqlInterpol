using System;
using System.Collections.Generic;
using SqlInterpol.Configuration;
using SqlInterpol.Pipeline;
using SqlInterpol.Segments;

namespace SqlInterpol.Dialects.Firebird;

/// <summary>
/// A structural rewriter for Firebird 3.0+ that transpiles <c>LIMIT</c>/<c>OFFSET</c> pagination into
/// SQL:2008 <c>OFFSET ... ROWS FETCH NEXT ... ROWS ONLY</c> / <c>FETCH FIRST ... ROWS ONLY</c>,
/// wraps bare <c>SELECT</c> projection parameters in explicit <c>CAST(...)</c> expressions (failing early
/// with <see cref="SqlDialectException"/> when untyped), rejects unsupported multi-row <c>INSERT ... RETURNING</c>,
/// and repositions deferred locking hints (<c>WITH LOCK</c>) to the end of the query.
/// </summary>
public class FirebirdSyntaxRewriter : SqlSyntaxRewriterBase
{
    /// <inheritdoc />
    protected override SqlSegment ProcessRecursiveSegments(SqlSegment segment, ISqlContext context)
    {
        if (segment.Value is SqlNestedQueryFragment nestedQuery)
        {
            var rewrittenInner = Rewrite(nestedQuery.Segments.ToList(), context).ToList();
            var newNested = new SqlNestedQueryFragment(rewrittenInner, nestedQuery.Reference)
            {
                ExcludeParentheses = nestedQuery.ExcludeParentheses
            };
            return new SqlSegment(segment.Type, newNested, segment.RenderMode, segment.Tags);
        }

        return segment;
    }

    /// <inheritdoc />
    protected override bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ISqlContext context) =>
        TryRewriteMergeUpsert(segment, segments, rewritten, ref i, context, static model => new FirebirdMergeFragment(model));

    /// <inheritdoc />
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

    /// <inheritdoc />
    protected override bool TryRewriteReturning(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        if (!segment.HasTag(SqlSegmentTag.ReturningKeyword))
            return false;

        if (IsMultiRowInsert(rewritten))
        {
            throw new SqlDialectException(SqlDialectKind.Firebird.ToString(), "multi-row INSERT ... RETURNING");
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

        if (segment.Value is string pagingValue)
        {
            int index = pagingValue.LastIndexOf(SqlKeyword.Limit.Value, StringComparison.OrdinalIgnoreCase);
            if (index > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, pagingValue[..index]));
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

    /// <inheritdoc />
    protected override void ApplyDeferredTransforms(List<SqlSegment> rewritten, ISqlContext context, SqlLockMode? deferredLock)
    {
        if (context.Options.Value.CrossDialectSqlTranspilation && context.ParameterCount > 0)
        {
            RewriteBareSelectParameters(rewritten, context);
        }

        if (deferredLock == SqlLockMode.Update) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\nWITH LOCK"));
        base.ApplyDeferredTransforms(rewritten, context, deferredLock);
    }

    private static void RewriteBareSelectParameters(List<SqlSegment> rewritten, ISqlContext context)
    {
        if (context is not ISqlContextInternal internalCtx)
            return;

        int parenDepth = 0;
        bool inString = false;
        bool inBlockComment = false;
        bool inLineComment = false;
        Stack<int>? selectDepths = null;

        for (int i = 0; i < rewritten.Count; i++)
        {
            var seg = rewritten[i];

            if (seg.HasTag(SqlSegmentTag.SelectKeyword) || seg.HasTag(SqlSegmentTag.SelectDistinctKeyword))
            {
                selectDepths ??= new Stack<int>(2);
                selectDepths.Push(parenDepth);
                continue;
            }

            if (selectDepths is { Count: > 0 } && selectDepths.Peek() == parenDepth && IsSelectTerminatingTag(seg))
            {
                selectDepths.Pop();
                continue;
            }

            if (seg.Type == SqlSegmentType.Parameter &&
                selectDepths is { Count: > 0 } &&
                selectDepths.Peek() == parenDepth &&
                seg.Value is string paramName &&
                IsBareSelectProjectionParameter(rewritten, i))
            {
                if (internalCtx.TryGetParameter(paramName, out var queryParam) && !queryParam.IsOutput)
                {
                    if (!FirebirdDialect.TryGetSqlTypeName(in queryParam, out var fbType))
                    {
                        throw new SqlDialectException(SqlDialectKind.Firebird.ToString(), "untyped SELECT parameter");
                    }

                    rewritten.Insert(i, new SqlSegment(SqlSegmentType.Literal, "CAST("));
                    rewritten.Insert(i + 2, new SqlSegment(SqlSegmentType.Literal, $" AS {fbType})"));
                    i += 2;
                    continue;
                }
            }

            if ((seg.Type == SqlSegmentType.Literal || seg.Type == SqlSegmentType.Raw) && seg.Value is string text)
            {
                for (int c = 0; c < text.Length; c++)
                {
                    char ch = text[c];
                    if (inString)
                    {
                        if (ch == '\'')
                        {
                            if (c + 1 < text.Length && text[c + 1] == '\'') c++;
                            else inString = false;
                        }
                        continue;
                    }
                    if (inBlockComment)
                    {
                        if (ch == '*' && c + 1 < text.Length && text[c + 1] == '/') { inBlockComment = false; c++; }
                        continue;
                    }
                    if (inLineComment)
                    {
                        if (ch == '\n' || ch == '\r') inLineComment = false;
                        continue;
                    }
                    if (ch == '\'') { inString = true; continue; }
                    if (ch == '/' && c + 1 < text.Length && text[c + 1] == '*') { inBlockComment = true; c++; continue; }
                    if (ch == '-' && c + 1 < text.Length && text[c + 1] == '-') { inLineComment = true; c++; continue; }

                    if (ch == '(') parenDepth++;
                    else if (ch == ')' && parenDepth > 0)
                    {
                        if (selectDepths is { Count: > 0 } && selectDepths.Peek() == parenDepth)
                            selectDepths.Pop();
                        parenDepth--;
                    }
                    else if (ch == ';' && parenDepth == 0)
                    {
                        selectDepths?.Clear();
                    }
                }
            }
        }
    }

    private static bool IsSelectTerminatingTag(SqlSegment seg) =>
        seg.HasTag(SqlSegmentTag.FromKeyword) ||
        seg.HasTag(SqlSegmentTag.IntoKeyword) ||
        seg.HasTag(SqlSegmentTag.WhereKeyword) ||
        seg.HasTag(SqlSegmentTag.UnionKeyword) ||
        seg.HasTag(SqlSegmentTag.UnionAllKeyword) ||
        seg.HasTag(SqlSegmentTag.ExceptKeyword) ||
        seg.HasTag(SqlSegmentTag.IntersectKeyword);

    private static bool IsBareSelectProjectionParameter(List<SqlSegment> rewritten, int index)
    {
        // 1. Check immediate preceding non-whitespace token
        bool validBefore = false;
        for (int b = index - 1; b >= 0; b--)
        {
            var prev = rewritten[b];
            if (prev.HasTag(SqlSegmentTag.SelectKeyword) || prev.HasTag(SqlSegmentTag.SelectDistinctKeyword))
            {
                validBefore = true;
                break;
            }

            if (prev.Type == SqlSegmentType.Literal && prev.Value is string prevText)
            {
                if (string.IsNullOrWhiteSpace(prevText)) continue;

                var trimmedEnd = prevText.AsSpan().TrimEnd();
                if (trimmedEnd.EndsWith(","))
                {
                    validBefore = true;
                }
                else if (EndsWithKeyword(trimmedEnd, "DISTINCT") || EndsWithKeyword(trimmedEnd, "SELECT"))
                {
                    validBefore = true;
                }
                break;
            }

            break;
        }

        if (!validBefore) return false;

        // 2. Check immediate following non-whitespace token
        for (int f = index + 1; f < rewritten.Count; f++)
        {
            var next = rewritten[f];
            if (IsSelectTerminatingTag(next)) return true;

            if (next.Type == SqlSegmentType.Literal && next.Value is string nextText)
            {
                if (string.IsNullOrWhiteSpace(nextText)) continue;

                var trimmedStart = nextText.AsSpan().TrimStart();
                if (trimmedStart.StartsWith(",") || trimmedStart.StartsWith(";"))
                    return true;

                if (StartsWithKeyword(trimmedStart, "AS") ||
                    StartsWithKeyword(trimmedStart, "FROM") ||
                    StartsWithKeyword(trimmedStart, "INTO") ||
                    StartsWithKeyword(trimmedStart, "WHERE") ||
                    StartsWithKeyword(trimmedStart, "UNION") ||
                    StartsWithKeyword(trimmedStart, "EXCEPT") ||
                    StartsWithKeyword(trimmedStart, "INTERSECT"))
                {
                    return true;
                }

                return false;
            }

            return false;
        }

        return true;
    }

    private static bool EndsWithKeyword(ReadOnlySpan<char> span, string keyword)
    {
        if (span.Length < keyword.Length) return false;
        if (!span[^keyword.Length..].Equals(keyword.AsSpan(), StringComparison.OrdinalIgnoreCase)) return false;
        return span.Length == keyword.Length || (!char.IsLetterOrDigit(span[^(keyword.Length + 1)]) && span[^(keyword.Length + 1)] != '_');
    }

    private static bool StartsWithKeyword(ReadOnlySpan<char> span, string keyword)
    {
        if (span.Length < keyword.Length) return false;
        if (!span[..keyword.Length].Equals(keyword.AsSpan(), StringComparison.OrdinalIgnoreCase)) return false;
        return span.Length == keyword.Length || (!char.IsLetterOrDigit(span[keyword.Length]) && span[keyword.Length] != '_');
    }

    private static bool IsMultiRowInsert(List<SqlSegment> rewritten)
    {
        int valuesIdx = -1;
        for (int j = rewritten.Count - 1; j >= 0; j--)
        {
            var seg = rewritten[j];
            if (seg.Value is SqlInsertValuesFragment insertFrag)
                return insertFrag.Assignments.Count > 1;

            if (valuesIdx < 0 &&
                (seg.HasTag(SqlSegmentTag.InsertValuesKeyword) ||
                 (seg.Type == SqlSegmentType.Literal && seg.Value is string lit &&
                  SqlRewriterHelpers.ContainsKeyword(lit, SqlKeyword.Values.Value))))
            {
                valuesIdx = j;
            }
        }

        if (valuesIdx < 0) return false;

        int tupleCount = 0;
        int depth = 0;
        bool inString = false;

        for (int k = valuesIdx; k < rewritten.Count; k++)
        {
            if (rewritten[k].Type != SqlSegmentType.Literal || rewritten[k].Value is not string lit) continue;
            int start = 0;
            if (k == valuesIdx)
            {
                int vIdx = lit.LastIndexOf(SqlKeyword.Values.Value, StringComparison.OrdinalIgnoreCase);
                if (vIdx >= 0) start = vIdx + SqlKeyword.Values.Value.Length;
            }

            for (int c = start; c < lit.Length; c++)
            {
                char ch = lit[c];
                if (inString)
                {
                    if (ch == '\'')
                    {
                        if (c + 1 < lit.Length && lit[c + 1] == '\'') c++;
                        else inString = false;
                    }
                    continue;
                }
                if (ch == '\'') { inString = true; continue; }
                if (ch == '(')
                {
                    if (depth == 0)
                    {
                        tupleCount++;
                        if (tupleCount > 1) return true;
                    }
                    depth++;
                }
                else if (ch == ')' && depth > 0) depth--;
            }
        }

        return false;
    }
}

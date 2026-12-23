using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

/// <summary>
/// Parses ANSI-standard <c>CALL procedure_name(args)</c> statements into a dialect-agnostic
/// <see cref="SqlProcedureCallFragment"/> when the active dialect requires procedure call transpilation.
/// </summary>
/// <remarks>
/// Dialects declaring <see cref="SqlFeature.Call"/> in <see cref="Dialects.ISqlDialect.SupportedFeatures"/>
/// pass through with zero allocations. All other dialects render the resulting
/// <see cref="SqlProcedureCallFragment"/> via <see cref="Dialects.ISqlDialect.RenderFragment"/>.
/// </remarks>
public class SqlProcedureCallRewriter : ISqlSegmentRewriter
{
    /// <inheritdoc />
    public bool IsApplicable(ISqlPipelineState state) =>
        state.Context.Options.Value.CrossDialectSqlTranspilation &&
        state.HasTag(SqlSegmentTag.CallKeyword);

    /// <inheritdoc />
    public IReadOnlyList<SqlSegment> Rewrite(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        // Dialects with native ANSI CALL support pass through with zero allocations when all arguments are Input-only.
        if (context.Dialect.SupportedFeatures.Contains(SqlFeature.Call) && !HasOutputParameter(segments, context))
        {
            return segments;
        }

        int callIdx = FindCallIndex(segments);
        if (callIdx < 0) return segments;

        var callSeg = segments[callIdx];
        var callText = callSeg.Value as string ?? string.Empty;
        int kwIdx = callText.IndexOf(SqlKeyword.Call.Value, StringComparison.OrdinalIgnoreCase);
        int searchOffset = kwIdx >= 0 ? kwIdx + SqlKeyword.Call.Value.Length : callText.Length;

        if (!TryFindArgumentBounds(segments, callIdx, searchOffset, out int openSegIdx, out int openCharIdx, out int closeSegIdx, out int closeCharIdx))
        {
            return segments;
        }

        var result = new List<SqlSegment>(segments.Count);

        // 1. Preserve segments preceding CALL
        for (int i = 0; i < callIdx; i++)
        {
            result.Add(segments[i]);
        }

        if (kwIdx > 0)
        {
            result.Add(new SqlSegment(SqlSegmentType.Literal, callText[..kwIdx], callSeg.RenderMode, null));
        }

        // 2. Extract procedure target segments between CALL and '('
        var procSegments = new List<SqlSegment>(2);
        if (openSegIdx == callIdx)
        {
            var procSlice = callText[searchOffset..openCharIdx];
            if (procSlice.Length > 0)
                procSegments.Add(new SqlSegment(SqlSegmentType.Literal, procSlice, callSeg.RenderMode, null));
        }
        else
        {
            if (searchOffset < callText.Length)
                procSegments.Add(new SqlSegment(SqlSegmentType.Literal, callText[searchOffset..], callSeg.RenderMode, null));

            for (int i = callIdx + 1; i < openSegIdx; i++)
                procSegments.Add(segments[i]);

            var openSeg = segments[openSegIdx];
            var openText = (string)openSeg.Value!;
            if (openCharIdx > 0)
                procSegments.Add(new SqlSegment(SqlSegmentType.Literal, openText[..openCharIdx], openSeg.RenderMode, openSeg.Tags));
        }

        // 3. Extract argument segments strictly inside '(' and ')'
        var argSegments = new List<SqlSegment>(Math.Max(0, closeSegIdx - openSegIdx + 1));
        var openLiteralSeg = segments[openSegIdx];
        var openLiteral = (string)openLiteralSeg.Value!;
        var closeLiteralSeg = segments[closeSegIdx];
        var closeLiteral = (string)closeLiteralSeg.Value!;

        if (openSegIdx == closeSegIdx)
        {
            var inner = openLiteral[(openCharIdx + 1)..closeCharIdx];
            if (inner.Length > 0)
                argSegments.Add(new SqlSegment(SqlSegmentType.Literal, inner, openLiteralSeg.RenderMode, null));
        }
        else
        {
            var afterOpen = openLiteral[(openCharIdx + 1)..];
            if (afterOpen.Length > 0)
                argSegments.Add(new SqlSegment(SqlSegmentType.Literal, afterOpen, openLiteralSeg.RenderMode, null));

            for (int i = openSegIdx + 1; i < closeSegIdx; i++)
                argSegments.Add(segments[i]);

            var beforeClose = closeLiteral[..closeCharIdx];
            if (beforeClose.Length > 0)
                argSegments.Add(new SqlSegment(SqlSegmentType.Literal, beforeClose, closeLiteralSeg.RenderMode, null));
        }

        // 4. Emit dialect-agnostic procedure call fragment
        result.Add(new SqlSegment(
            SqlSegmentType.Raw,
            new SqlProcedureCallFragment(
                new SqlSegmentCollectionFragment(procSegments),
                new SqlSegmentCollectionFragment(argSegments))));

        // 5. Preserve trailing text and segments after ')'
        var afterClose = closeLiteral[(closeCharIdx + 1)..];
        if (afterClose.Length > 0)
            result.Add(new SqlSegment(SqlSegmentType.Literal, afterClose, closeLiteralSeg.RenderMode, closeLiteralSeg.Tags));

        for (int i = closeSegIdx + 1; i < segments.Count; i++)
            result.Add(segments[i]);

        return result;
    }

    private static bool HasOutputParameter(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        if (context is not ISqlContextInternal internalCtx)
            return false;

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Type == SqlSegmentType.Parameter &&
                seg.Value is string key &&
                internalCtx.TryGetParameter(key, out var qp) &&
                qp.IsOutput)
            {
                return true;
            }
        }

        return false;
    }

    private static int FindCallIndex(IReadOnlyList<SqlSegment> segments)
    {
        for (int i = 0; i < segments.Count; i++)
        {
            if (segments[i].HasTag(SqlSegmentTag.CallKeyword)) return i;
        }
        return -1;
    }

    /// <summary>
    /// Finds the '(' and ')' positions delimiting the argument list, ignoring parentheses inside single-quoted SQL strings.
    /// </summary>
    private static bool TryFindArgumentBounds(
        IReadOnlyList<SqlSegment> segments,
        int startIdx,
        int startCharOffset,
        out int openSegIdx,
        out int openCharIdx,
        out int closeSegIdx,
        out int closeCharIdx)
    {
        openSegIdx = openCharIdx = closeSegIdx = closeCharIdx = -1;
        int depth = 0;
        bool inString = false;

        for (int i = startIdx; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Type != SqlSegmentType.Literal || seg.Value is not string text) continue;

            int jStart = i == startIdx ? startCharOffset : 0;
            for (int j = jStart; j < text.Length; j++)
            {
                char c = text[j];
                if (inString)
                {
                    if (c == '\'')
                    {
                        if (j + 1 < text.Length && text[j + 1] == '\'') j++;
                        else inString = false;
                    }
                    continue;
                }

                if (c == '\'')
                {
                    inString = true;
                    continue;
                }

                if (c == '(')
                {
                    if (openSegIdx < 0) { openSegIdx = i; openCharIdx = j; }
                    depth++;
                }
                else if (c == ')')
                {
                    depth--;
                    if (depth == 0 && openSegIdx >= 0)
                    {
                        closeSegIdx = i;
                        closeCharIdx = j;
                        return true;
                    }
                }
            }
        }

        return false;
    }
}

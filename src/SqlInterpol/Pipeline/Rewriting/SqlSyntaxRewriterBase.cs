using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

/// <summary>
/// An abstract base class that centralizes segment iteration, literal modification, and clause hunting
/// to keep dialect-specific structural rewriters perfectly DRY.
/// </summary>
public abstract class SqlSyntaxRewriterBase : ISqlSegmentRewriter
{
    public virtual bool IsApplicable(ISqlPipelineState state) => true;

    public virtual IReadOnlyList<SqlSegment> Rewrite(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        bool transpile = context.Options.Value.CrossDialectSqlTranspilation;
        var rewritten = new List<SqlSegment>(segments.Count);
        bool droppedAs = false; // Tracks dropped 'AS' keywords to clean up trailing spaces
        SqlLockMode? deferredLock = null;

        for (int i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];

            // 1. Recursive Pass
            segment = ProcessRecursiveSegments(segment, context);
            if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlProcedureCallFragment procCall)
            {
                var rewrittenProc = Rewrite(procCall.Procedure.Segments, context);
                var rewrittenArgs = Rewrite(procCall.Arguments.Segments, context);
                segment = new SqlSegment(
                    SqlSegmentType.Raw,
                    new SqlProcedureCallFragment(
                        new SqlSegmentCollectionFragment(rewrittenProc),
                        new SqlSegmentCollectionFragment(rewrittenArgs)),
                    segment.RenderMode,
                    segment.Tags);
            }

            // 2. Table Alias 'AS' Stripping
            if (DropTableAliasAsKeyword && segment.HasTag(SqlSegmentTag.TableAliasAsKeyword))
            {
                droppedAs = true;
                continue; 
            }

            // 3. Literal Text Modifications
            if (segment.Type == SqlSegmentType.Literal && segment.Value is string literalValue)
            {
                var newValue = literalValue;

                if (droppedAs)
                {
                    if (newValue.StartsWith(" ")) newValue = newValue[1..];
                    droppedAs = false;
                }

                if (transpile)
                {
                    if (segment.HasTag(SqlSegmentTag.TrueKeyword)) newValue = TranspileTrueKeyword(newValue);
                    else if (segment.HasTag(SqlSegmentTag.FalseKeyword)) newValue = TranspileFalseKeyword(newValue);
                    else if (segment.HasTag(SqlSegmentTag.ConcatOperator)) newValue = TranspileConcatOperator(newValue);

                    newValue = ProcessLiteral(newValue);
                }

                if (!ReferenceEquals(newValue, literalValue))
                {
                    segment = new SqlSegment(SqlSegmentType.Literal, newValue, segment.RenderMode, segment.Tags);
                }
            }
            else if (droppedAs)
            {
                droppedAs = false;
            }

            // 4. Locking Hints
            if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlLockFragment lockFrag)
            {
                if (TryRewriteLock(lockFrag, segments, rewritten, ref i, ref deferredLock)) continue;
            }

            // 5. Upsert (ON CONFLICT) Check
            if (transpile && TryRewriteUpsert(segment, segments, rewritten, ref i, context)) continue;

            // 6. Returning Check
            if (TryRewriteReturning(segment, segments, rewritten, ref i)) continue;

            // 7. Paging (LIMIT/OFFSET) Check
            if (TryRewritePaging(segment, segments, rewritten, ref i)) continue;

            // 8. Pass-Through
            rewritten.Add(segment);
        }

        ApplyDeferredTransforms(rewritten, context, deferredLock);

        return rewritten;
    }
    
    // Fast Token Hooks
    protected virtual string TranspileTrueKeyword(string value) => value;
    protected virtual string TranspileFalseKeyword(string value) => value;
    protected virtual string TranspileConcatOperator(string value) => value;
    
    protected virtual bool DropTableAliasAsKeyword => false;

    protected virtual SqlSegment ProcessRecursiveSegments(SqlSegment segment, ISqlContext context) => segment;
    protected virtual string ProcessLiteral(string literal) => literal;

    protected static void TrimTrailingLockWhitespace(List<SqlSegment> rewritten)
    {
        while (rewritten.Count > 0)
        {
            var last = rewritten[^1];
            if (last.Type == SqlSegmentType.Literal && last.Value is string s)
            {
                if (string.IsNullOrWhiteSpace(s))
                {
                    rewritten.RemoveAt(rewritten.Count - 1);
                    continue;
                }

                var trimmed = s.TrimEnd();
                if (trimmed.Length != s.Length)
                {
                    rewritten[^1] = new SqlSegment(SqlSegmentType.Literal, trimmed, last.RenderMode, last.Tags);
                }
            }
            break;
        }
    }

    protected virtual bool TryRewriteLock(SqlLockFragment lockFrag, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i) => false;
    protected virtual bool TryRewriteLock(SqlLockFragment lockFrag, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ref SqlLockMode? deferredLock)
        => TryRewriteLock(lockFrag, segments, rewritten, ref i);
    protected virtual bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i) => false;
    protected virtual bool TryRewriteUpsert(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i, ISqlContext context)
        => TryRewriteUpsert(segment, segments, rewritten, ref i);
    protected virtual bool TryRewriteReturning(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i) => false;
    protected virtual bool TryRewritePaging(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i) => false;

    protected virtual void ApplyDeferredTransforms(List<SqlSegment> rewritten, ISqlContext context, SqlLockMode? deferredLock)
        => ApplyDeferredTransforms(rewritten, context);
    
    protected virtual void ApplyDeferredTransforms(List<SqlSegment> rewritten, ISqlContext context)
    {
        int upAsIdx = rewritten.FindIndex(s => s.Type == SqlSegmentType.Raw && s.Value is SqlUpdateAsFragment);
        bool isAlreadyElevated = rewritten.Any(s => s.Type == SqlSegmentType.Raw && (s.Value is SqlUpdateCteFragment || s.Value is SqlUpdateSubqueryFragment));

        if (upAsIdx > -1 && !isAlreadyElevated)
        {
            var upAsFrag = (SqlUpdateAsFragment)rewritten[upAsIdx].Value!;
            int setFragIdx = rewritten.FindIndex(upAsIdx + 1, s => s.Value is SqlSetFragment);
            int whereKeywordIdx = rewritten.FindIndex(upAsIdx + 1, s => s.HasTag(SqlSegmentTag.WhereKeyword));

            if (setFragIdx > -1)
            {
                var setFrag = (SqlSetFragment)rewritten[setFragIdx].Value!;
                var multiTableUpdate = CreateMultiTableUpdate(upAsFrag, setFrag, rewritten, whereKeywordIdx, context);
                
                if (multiTableUpdate != null)
                {
                    rewritten.RemoveRange(upAsIdx, rewritten.Count - upAsIdx);
                    rewritten.Add(new SqlSegment(SqlSegmentType.Raw, multiTableUpdate));
                }
            }
        }
    }

    protected virtual SqlMultiTableUpdateFragment? CreateMultiTableUpdate(SqlUpdateAsFragment upAsFrag, SqlSetFragment setFrag, List<SqlSegment> rewritten, int whereKeywordIdx, ISqlContext context)
        => null;

    // Shared Rewriter Utilities
    protected bool TryRewriteStandardOnConflict(SqlSegment segment, IReadOnlyList<SqlSegment> segments, List<SqlSegment> rewritten, ref int i)
    {
        bool isOnConflict = segment.HasTag(SqlSegmentTag.OnConflictKeyword) || 
             (segment.Type == SqlSegmentType.Literal && segment.Value is string s1 && SqlRewriterHelpers.ContainsKeyword(s1, SqlKeyword.OnConflict.Value));

        if (!isOnConflict) return false;
        
        var conflictCols = new List<ISqlProjection>();
        int doIdx = -1;
        int lookahead = 1;

        while (i + lookahead < segments.Count)
        {
            var next = segments[i + lookahead];
            bool isDo = next.HasTag(SqlSegmentTag.DoUpdateSetKeyword) || 
                         (next.Type == SqlSegmentType.Literal && next.Value is string s2 && SqlRewriterHelpers.ContainsKeyword(s2, SqlKeyword.Do.Value));

            if (isDo)
            {
                doIdx = i + lookahead;
                break;
            }

            if (next.Value is SqlColumnReferenceBase colRefBase) conflictCols.Add(new SqlUnqualifiedColumn(colRefBase.ColumnName));
            else if (next.Value is ISqlProjection p) conflictCols.Add(p);
            
            lookahead++;
        }

        if (doIdx > -1 && conflictCols.Count > 0)
        {
            if (segment.Value is string text)
            {
                int idx = text.LastIndexOf(SqlKeyword.OnConflict.Value, StringComparison.OrdinalIgnoreCase);
                if (idx > 0)
                {
                    var preceding = text[..idx].TrimEnd();
                    if (preceding.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, preceding));
                }
            }

            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\nON CONFLICT "));
            rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlConflictTargetFragment(conflictCols)));
            
            // Revert SqlCoreSyntaxRewriter's parenthesis mutation!
            var doSegment = segments[doIdx];
            if (doSegment.Value is string doText)
            {
                string cleanDoText = doText.TrimStart();
                if (cleanDoText.StartsWith(')'))
                {
                    cleanDoText = cleanDoText[1..].TrimStart();
                    rewritten.Add(new SqlSegment(SqlSegmentType.Literal, "\n" + cleanDoText, doSegment.RenderMode, doSegment.Tags));
                }
                else
                {
                    rewritten.Add(doSegment);
                }
            }
            else
            {
                rewritten.Add(doSegment);
            }

            i = doIdx; // Set index to doIdx so the loop increments to doIdx + 1, skipping it!
            return true;
        }

        return false;
    }

    protected bool TryRewriteMergeUpsert(
        SqlSegment segment,
        IReadOnlyList<SqlSegment> segments,
        List<SqlSegment> rewritten,
        ref int i,
        ISqlContext context,
        Func<SqlMergeUpsertModel, ISqlFragment> fragmentFactory)
    {
        bool isOnConflict = segment.HasTag(SqlSegmentTag.OnConflictKeyword) ||
            (segment.Type == SqlSegmentType.Literal && segment.Value is string s1 && SqlRewriterHelpers.ContainsKeyword(s1, SqlKeyword.OnConflict.Value));

        if (!isOnConflict) return false;

        ISqlEntityBase? targetTable = null;
        SqlInsertValuesFragment? insertFrag = null;
        int tableIndex = -1;

        for (int j = rewritten.Count - 1; j >= 0; j--)
        {
            if (rewritten[j].Value is SqlInsertValuesFragment ins && insertFrag is null)
                insertFrag = ins;
            else if (rewritten[j].Value is ISqlEntityBase t && targetTable is null)
            {
                targetTable = t;
                tableIndex = j;
            }
        }

        // Locate DO clause and collect conflict target columns
        var conflictCols = new List<ISqlProjection>();
        int doIdx = -1;

        if (segment.Type == SqlSegmentType.Literal && segment.Value is string selfText)
        {
            int ocIdx = selfText.LastIndexOf(SqlKeyword.OnConflict.Value, StringComparison.OrdinalIgnoreCase);
            string afterOc = ocIdx >= 0 ? selfText[(ocIdx + SqlKeyword.OnConflict.Value.Length)..] : selfText;
            if (SqlRewriterHelpers.ContainsKeyword(afterOc, SqlKeyword.Do.Value))
            {
                doIdx = i;
            }
        }

        for (int k = i + 1; doIdx < 0 && k < segments.Count; k++)
        {
            var next = segments[k];
            bool isDo = next.HasTag(SqlSegmentTag.DoUpdateSetKeyword) ||
                (next.Type == SqlSegmentType.Literal && next.Value is string s2 && SqlRewriterHelpers.ContainsKeyword(s2, SqlKeyword.Do.Value));

            if (isDo)
            {
                doIdx = k;
                break;
            }

            if (next.Value is SqlColumnReferenceBase colRefBase)
                conflictCols.Add(new SqlUnqualifiedColumn(colRefBase.ColumnName));
            else if (next.Value is ISqlProjection p)
                conflictCols.Add(p);
        }

        if (doIdx < 0 || IsDoNothingClause(segments, doIdx) || conflictCols.Count == 0)
        {
            throw new SqlDialectException(context.Dialect.Kind.ToString(), "ON CONFLICT DO NOTHING");
        }

        // Extract either SqlSetFragment or manual DO UPDATE SET assignments
        SqlSetFragment? setFrag = null;
        int endIdx = -1;
        int setKeywordIdx = -1;

        for (int k = doIdx; k < segments.Count; k++)
        {
            if (segments[k].Value is SqlSetFragment sf)
            {
                setFrag = sf;
                endIdx = k;
                break;
            }
            if (setKeywordIdx < 0 &&
                (segments[k].HasTag(SqlSegmentTag.SetKeyword) ||
                 (segments[k].Type == SqlSegmentType.Literal && segments[k].Value is string sLit && SqlRewriterHelpers.ContainsKeyword(sLit, SqlKeyword.Set.Value))))
            {
                setKeywordIdx = k;
            }
        }

        List<(ISqlProjection Column, IReadOnlyList<SqlSegment> ValueSegments)>? manualUpdates = null;
        if (setFrag is null)
        {
            if (setKeywordIdx < 0 || !TryParseManualUpdateAssignments(segments, setKeywordIdx, out manualUpdates, out endIdx))
            {
                throw new SqlDialectException(context.Dialect.Kind.ToString(), "ON CONFLICT DO NOTHING");
            }
        }

        if (tableIndex < 0 || targetTable is null)
            return false;

        List<ISqlProjection>? manualInsertCols = null;
        List<IReadOnlyList<IReadOnlyList<SqlSegment>>>? manualInsertRows = null;

        if (insertFrag is null)
        {
            string? prefixBeforeOnConflict = null;
            if (segment.Type == SqlSegmentType.Literal && segment.Value is string ocLit)
            {
                int ocPos = ocLit.LastIndexOf(SqlKeyword.OnConflict.Value, StringComparison.OrdinalIgnoreCase);
                if (ocPos > 0) prefixBeforeOnConflict = ocLit[..ocPos];
            }

            if (!TryParseManualInsertColumnsAndRows(rewritten, tableIndex, prefixBeforeOnConflict, out manualInsertCols, out manualInsertRows))
                return false;
        }

        int insertKeywordIndex = tableIndex > 0 ? tableIndex - 1 : 0;
        for (int k = tableIndex; k >= 0; k--)
        {
            if (rewritten[k].Type == SqlSegmentType.Literal &&
                rewritten[k].Value is string kLit &&
                SqlRewriterHelpers.ContainsKeyword(kLit, SqlKeyword.Insert.Value))
            {
                insertKeywordIndex = k;
                break;
            }
        }

        string? leadingBeforeInsert = null;
        if (rewritten[insertKeywordIndex].Type == SqlSegmentType.Literal && rewritten[insertKeywordIndex].Value is string insText)
        {
            int insPos = insText.LastIndexOf(SqlKeyword.Insert.Value, StringComparison.OrdinalIgnoreCase);
            if (insPos > 0 && !string.IsNullOrWhiteSpace(insText[..insPos]))
                leadingBeforeInsert = insText[..insPos];
        }

        rewritten.RemoveRange(insertKeywordIndex, rewritten.Count - insertKeywordIndex);
        if (leadingBeforeInsert is not null)
            rewritten.Add(new SqlSegment(SqlSegmentType.Literal, leadingBeforeInsert));

        var model = new SqlMergeUpsertModel(
            targetTable,
            conflictCols,
            insertFrag,
            manualInsertCols,
            manualInsertRows,
            setFrag,
            manualUpdates);

        rewritten.Add(new SqlSegment(SqlSegmentType.Raw, fragmentFactory(model)));
        i = endIdx;
        return true;
    }

    private static bool IsDoNothingClause(IReadOnlyList<SqlSegment> segments, int doIdx)
    {
        if (segments[doIdx].Value is string doText)
        {
            if (doText.Contains("DO NOTHING", StringComparison.OrdinalIgnoreCase))
                return true;

            if (doText.TrimEnd().EndsWith("DO", StringComparison.OrdinalIgnoreCase) ||
                doText.Trim().Equals("DO", StringComparison.OrdinalIgnoreCase))
            {
                int nextIdx = doIdx + 1;
                while (nextIdx < segments.Count &&
                       segments[nextIdx].Type == SqlSegmentType.Literal &&
                       string.IsNullOrWhiteSpace(segments[nextIdx].Value as string))
                {
                    nextIdx++;
                }

                if (nextIdx < segments.Count &&
                    segments[nextIdx].Type == SqlSegmentType.Literal &&
                    segments[nextIdx].Value is string nextText &&
                    nextText.TrimStart().StartsWith("NOTHING", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryParseManualInsertColumnsAndRows(
        List<SqlSegment> rewritten,
        int tableIndex,
        string? prefixBeforeOnConflict,
        out List<ISqlProjection> insertColumns,
        out List<IReadOnlyList<IReadOnlyList<SqlSegment>>> insertRows)
    {
        insertColumns = [];
        insertRows = [];

        int valuesIdx = -1;
        for (int j = tableIndex + 1; j < rewritten.Count; j++)
        {
            if (rewritten[j].HasTag(SqlSegmentTag.InsertValuesKeyword) ||
                (rewritten[j].Type == SqlSegmentType.Literal && rewritten[j].Value is string vLit && SqlRewriterHelpers.ContainsKeyword(vLit, SqlKeyword.Values.Value)))
            {
                valuesIdx = j;
                break;
            }
        }

        if (valuesIdx < 0) return false;

        for (int j = tableIndex + 1; j < valuesIdx; j++)
        {
            if (rewritten[j].Value is SqlColumnReferenceBase colRef)
                insertColumns.Add(new SqlUnqualifiedColumn(colRef.ColumnName));
            else if (rewritten[j].Value is ISqlProjection proj)
                insertColumns.Add(proj);
        }

        if (insertColumns.Count == 0) return false;

        var valueStream = new List<SqlSegment>();
        if (rewritten[valuesIdx].Type == SqlSegmentType.Literal && rewritten[valuesIdx].Value is string valKwText)
        {
            int kwPos = valKwText.LastIndexOf(SqlKeyword.Values.Value, StringComparison.OrdinalIgnoreCase);
            if (kwPos >= 0)
            {
                string afterKw = valKwText[(kwPos + SqlKeyword.Values.Value.Length)..];
                if (!string.IsNullOrWhiteSpace(afterKw))
                    valueStream.Add(new SqlSegment(SqlSegmentType.Literal, afterKw));
            }
        }

        for (int j = valuesIdx + 1; j < rewritten.Count; j++)
            valueStream.Add(rewritten[j]);

        if (!string.IsNullOrEmpty(prefixBeforeOnConflict))
            valueStream.Add(new SqlSegment(SqlSegmentType.Literal, prefixBeforeOnConflict));

        int depth = 0;
        bool inString = false;
        List<IReadOnlyList<SqlSegment>>? currentRow = null;
        List<SqlSegment>? currentCell = null;

        void FlushCell()
        {
            if (currentRow is null || currentCell is null) return;
            TrimWhitespaceSegments(currentCell);
            currentRow.Add(currentCell);
            currentCell = [];
        }

        foreach (var seg in valueStream)
        {
            if (seg.Type == SqlSegmentType.Literal && seg.Value is string text)
            {
                int chunkStart = 0;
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

                    if (ch == '\'') { inString = true; continue; }

                    if (ch == '(')
                    {
                        if (depth == 0)
                        {
                            currentRow = [];
                            currentCell = [];
                            chunkStart = c + 1;
                        }
                        depth++;
                    }
                    else if (ch == ')')
                    {
                        depth--;
                        if (depth == 0 && currentRow is not null && currentCell is not null)
                        {
                            if (c > chunkStart)
                                currentCell.Add(new SqlSegment(SqlSegmentType.Literal, text[chunkStart..c]));
                            FlushCell();
                            if (currentRow.Count != insertColumns.Count) return false;
                            insertRows.Add(currentRow);
                            currentRow = null;
                            currentCell = null;
                            chunkStart = c + 1;
                        }
                    }
                    else if (ch == ',' && depth == 1 && currentCell is not null)
                    {
                        if (c > chunkStart)
                            currentCell.Add(new SqlSegment(SqlSegmentType.Literal, text[chunkStart..c]));
                        FlushCell();
                        chunkStart = c + 1;
                    }
                }

                if (depth >= 1 && currentCell is not null && chunkStart < text.Length)
                {
                    currentCell.Add(new SqlSegment(SqlSegmentType.Literal, text[chunkStart..]));
                }
            }
            else if (depth >= 1 && currentCell is not null)
            {
                currentCell.Add(seg);
            }
        }

        return insertRows.Count > 0;
    }

    private static bool TryParseManualUpdateAssignments(
        IReadOnlyList<SqlSegment> segments,
        int setKeywordIdx,
        out List<(ISqlProjection Column, IReadOnlyList<SqlSegment> ValueSegments)> assignments,
        out int endIdx)
    {
        assignments = [];
        endIdx = setKeywordIdx;

        var slice = new List<SqlSegment>();
        if (segments[setKeywordIdx].Type == SqlSegmentType.Literal && segments[setKeywordIdx].Value is string setLit)
        {
            int pos = setLit.LastIndexOf(SqlKeyword.Set.Value, StringComparison.OrdinalIgnoreCase);
            if (pos >= 0)
            {
                string after = setLit[(pos + SqlKeyword.Set.Value.Length)..];
                if (!string.IsNullOrWhiteSpace(after))
                    slice.Add(new SqlSegment(SqlSegmentType.Literal, after));
            }
        }

        for (int k = setKeywordIdx + 1; k < segments.Count; k++)
        {
            var seg = segments[k];
            if (seg.HasTag(SqlSegmentTag.ReturningKeyword) ||
                seg.HasTag(SqlSegmentTag.WhereKeyword) ||
                seg.Value is SqlLockFragment)
            {
                break;
            }

            if (seg.Type == SqlSegmentType.Literal && seg.Value is string lit)
            {
                int semi = lit.IndexOf(';');
                if (semi >= 0)
                {
                    if (semi > 0) slice.Add(new SqlSegment(SqlSegmentType.Literal, lit[..semi]));
                    endIdx = k;
                    break;
                }
            }

            slice.Add(seg);
            endIdx = k;
        }

        if (slice.Count == 0) return false;

        // Split slice at top-level commas into individual `col = expr` items
        var items = new List<List<SqlSegment>>();
        var current = new List<SqlSegment>();
        int depth = 0;
        bool inString = false;

        foreach (var seg in slice)
        {
            if (seg.Type == SqlSegmentType.Literal && seg.Value is string text)
            {
                int start = 0;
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
                    if (ch == '\'') { inString = true; continue; }
                    if (ch == '(') depth++;
                    else if (ch == ')' && depth > 0) depth--;
                    else if (ch == ',' && depth == 0)
                    {
                        if (c > start) current.Add(new SqlSegment(SqlSegmentType.Literal, text[start..c]));
                        items.Add(current);
                        current = [];
                        start = c + 1;
                    }
                }
                if (start < text.Length)
                    current.Add(new SqlSegment(SqlSegmentType.Literal, text[start..]));
            }
            else
            {
                current.Add(seg);
            }
        }
        if (current.Count > 0) items.Add(current);

        foreach (var item in items)
        {
            ISqlProjection? col = null;
            var rhs = new List<SqlSegment>();
            bool pastEquals = false;

            foreach (var seg in item)
            {
                if (!pastEquals)
                {
                    if (col is null)
                    {
                        if (seg.Value is SqlColumnReferenceBase colRef)
                        {
                            col = new SqlUnqualifiedColumn(colRef.ColumnName);
                            continue;
                        }
                        if (seg.Value is ISqlProjection proj)
                        {
                            col = proj;
                            continue;
                        }
                    }

                    if (seg.Type == SqlSegmentType.Literal && seg.Value is string lit)
                    {
                        int eqIdx = lit.IndexOf('=');
                        if (eqIdx >= 0)
                        {
                            if (col is null)
                            {
                                string rawCol = lit[..eqIdx].Trim().Trim('[', ']', '"', '`');
                                if (rawCol.Length > 0) col = new SqlUnqualifiedColumn(rawCol);
                            }
                            pastEquals = true;
                            string afterEq = lit[(eqIdx + 1)..];
                            if (!string.IsNullOrWhiteSpace(afterEq))
                                rhs.Add(new SqlSegment(SqlSegmentType.Literal, afterEq));
                        }
                    }
                }
                else
                {
                    rhs.Add(seg);
                }
            }

            TrimWhitespaceSegments(rhs);
            if (col is null || rhs.Count == 0) return false;
            assignments.Add((col, rhs));
        }

        return assignments.Count > 0;
    }

    private static void TrimWhitespaceSegments(List<SqlSegment> list)
    {
        while (list.Count > 0 && list[0].Type == SqlSegmentType.Literal && list[0].Value is string first)
        {
            string trimmed = first.TrimStart();
            if (trimmed.Length == 0) list.RemoveAt(0);
            else
            {
                if (trimmed.Length != first.Length)
                    list[0] = new SqlSegment(SqlSegmentType.Literal, trimmed, list[0].RenderMode, list[0].Tags);
                break;
            }
        }

        while (list.Count > 0 && list[^1].Type == SqlSegmentType.Literal && list[^1].Value is string last)
        {
            string trimmed = last.TrimEnd();
            if (trimmed.Length == 0) list.RemoveAt(list.Count - 1);
            else
            {
                if (trimmed.Length != last.Length)
                    list[^1] = new SqlSegment(SqlSegmentType.Literal, trimmed, list[^1].RenderMode, list[^1].Tags);
                break;
            }
        }
    }

    protected class SqlUnqualifiedColumn : ISqlProjection
    {
        private readonly string _columnName;
        public ISqlReference Reference => null!; 
        public string PropertyName => _columnName;

        public SqlUnqualifiedColumn(string columnName) => _columnName = columnName;

        public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default) => context.Dialect.QuoteIdentifier(_columnName);
    }

    protected class SqlConflictTargetFragment : ISqlFragment
    {
        private readonly IReadOnlyList<ISqlProjection> _columns;

        public SqlConflictTargetFragment(IReadOnlyList<ISqlProjection> columns) => _columns = columns;

        public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
        {
            var cols = _columns.Select(c => c.ToSql(context, SqlRenderMode.BaseName));
            return $"({string.Join(", ", cols)})";
        }
    }
}
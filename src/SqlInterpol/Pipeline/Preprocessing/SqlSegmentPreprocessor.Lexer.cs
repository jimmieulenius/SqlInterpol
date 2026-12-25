using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

public partial class SqlSegmentPreprocessor
{
    private void ProcessTextLiteral(SqlSegment segment, IReadOnlyList<SqlSegment> segments, int i, SqlPreprocessorState state)
    {
        string text = (string)segment.Value!;
        if (text.Contains(';')) state.ForceBaseNamePhase = false;

        bool isEligibleForAlias = state.Refined.Count > 0 && 
            (state.Refined[^1].Type == SqlSegmentType.Reference || 
             state.Refined[^1].Type == SqlSegmentType.Raw ||
             state.Refined[^1].Value is ISqlProjection ||
             state.Refined[^1].Value is ISqlFragment);

        if (isEligibleForAlias)
        {
            TryExtractInlineAlias(ref text, segment, state);
        }

        bool transpilation = state.Context.Options.Value.CrossDialectSqlTranspilation;
        bool hasKeywordTags = state.Context.Options.HasKeywordTags;
        var keywordTagsDict = hasKeywordTags ? state.Context.Options.KeywordTags : null;

        int lastSplitIdx = 0;
        for (int j = 0; j < text.Length; j++)
        {
            char c = text[j];
            if (state.InString) { if (c == '\'') { if (j + 1 < text.Length && text[j + 1] == '\'') j++; else state.InString = false; } continue; }
            if (state.InBlockCmt) { if (c == '*' && j + 1 < text.Length && text[j + 1] == '/') { state.InBlockCmt = false; j++; } continue; }
            if (state.InLineCmt) { if (c == '\n' || c == '\r') state.InLineCmt = false; continue; }
            if (c == '\'') { state.InString = true; continue; }
            if (c == '/' && j + 1 < text.Length && text[j + 1] == '*') { state.InBlockCmt = true; j++; continue; }
            if (c == '-' && j + 1 < text.Length && text[j + 1] == '-') { state.InLineCmt = true; j++; continue; }
            
            if (c == '(') { state.PushState(); continue; }
            if (c == ')') { state.PopState(); continue; }

            // ====================================================================
            // NATIVE STRING CONCATENATION '||'
            // ====================================================================
            if (transpilation && c == '|' && j + 1 < text.Length && text[j + 1] == '|')
            {
                if (j > lastSplitIdx) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, text[lastSplitIdx..j], segment.RenderMode, segment.Tags));
                state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, "||", null, SqlSegmentTag.Single(SqlSegmentTag.ConcatOperator)));
                j++; 
                lastSplitIdx = j + 1;
                continue;
            }

            bool isWordBoundary = j == 0 || (!char.IsLetterOrDigit(text[j - 1]) && text[j - 1] != '_');
            if (isWordBoundary)
            {
                var span = text.AsSpan(j);
                string? matchedWord = null;
                string? targetTag = null;
                string[]? targetTags = null; 

                if (MatchKeyword(span, SqlKeyword.Create.Value))         { matchedWord = SqlKeyword.Create.Value;   targetTag = SqlSegmentTag.CreateKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Drop.Value))      { matchedWord = SqlKeyword.Drop.Value;     targetTag = SqlSegmentTag.DropKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Alter.Value))     { matchedWord = SqlKeyword.Alter.Value;    targetTag = SqlSegmentTag.AlterKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Truncate.Value))  { matchedWord = SqlKeyword.Truncate.Value; targetTag = SqlSegmentTag.TruncateKeyword; }
                else if (MatchKeyword(span, SqlKeyword.SelectDistinct.Value))  { matchedWord = SqlKeyword.SelectDistinct.Value; targetTag = SqlSegmentTag.SelectDistinctKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Select.Value))     { matchedWord = SqlKeyword.Select.Value;   targetTag = SqlSegmentTag.SelectKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Update.Value))     { matchedWord = SqlKeyword.Update.Value;   targetTag = SqlSegmentTag.UpdateKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Set.Value))        { matchedWord = SqlKeyword.Set.Value;      targetTag = SqlSegmentTag.SetKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Insert.Value))     { matchedWord = SqlKeyword.Insert.Value;   targetTag = SqlSegmentTag.InsertKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Into.Value))       { matchedWord = SqlKeyword.Into.Value;     targetTag = transpilation && state.CurrentClauseTag == SqlSegmentTag.ReturningKeyword ? SqlSegmentTag.ReturningIntoKeyword : SqlSegmentTag.IntoKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Values.Value))     { matchedWord = SqlKeyword.Values.Value;   targetTag = SqlSegmentTag.InsertValuesKeyword; }
                else if (MatchKeyword(span, SqlKeyword.From.Value))       { matchedWord = SqlKeyword.From.Value;     targetTag = SqlSegmentTag.FromKeyword; }
                else if (state.ActiveDmlKeyword == SqlKeyword.Delete.Value && MatchKeyword(span, SqlKeyword.Using.Value)) { matchedWord = SqlKeyword.Using.Value; targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.InnerJoin.Value))  { matchedWord = SqlKeyword.InnerJoin.Value; targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.LeftJoin.Value))   { matchedWord = SqlKeyword.LeftJoin.Value;  targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.RightJoin.Value))  { matchedWord = SqlKeyword.RightJoin.Value; targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.CrossJoin.Value))  { matchedWord = SqlKeyword.CrossJoin.Value; targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Join.Value))       { matchedWord = SqlKeyword.Join.Value;     targetTag = SqlSegmentTag.FromKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Where.Value))      { matchedWord = SqlKeyword.Where.Value;    targetTag = SqlSegmentTag.WhereKeyword; }
                else if (MatchKeyword(span, SqlKeyword.OrderBy.Value))    { matchedWord = SqlKeyword.OrderBy.Value;   targetTag = SqlSegmentTag.WhereKeyword; } 
                else if (MatchKeyword(span, SqlKeyword.GroupBy.Value))    { matchedWord = SqlKeyword.GroupBy.Value;   targetTag = SqlSegmentTag.WhereKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Having.Value))     { matchedWord = SqlKeyword.Having.Value;   targetTag = SqlSegmentTag.WhereKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Delete.Value))     { matchedWord = SqlKeyword.Delete.Value;    targetTag = SqlSegmentTag.DeleteKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Call.Value))        { matchedWord = SqlKeyword.Call.Value;      targetTag = SqlSegmentTag.CallKeyword; }
                else if (MatchKeyword(span, SqlKeyword.UnionAll.Value))    { matchedWord = SqlKeyword.UnionAll.Value;  targetTag = SqlSegmentTag.UnionAllKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Union.Value))       { matchedWord = SqlKeyword.Union.Value;     targetTag = SqlSegmentTag.UnionKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Intersect.Value))   { matchedWord = SqlKeyword.Intersect.Value; targetTag = SqlSegmentTag.IntersectKeyword; }
                else if (MatchKeyword(span, SqlKeyword.Except.Value))      { matchedWord = SqlKeyword.Except.Value;    targetTag = SqlSegmentTag.ExceptKeyword; }
                
                // ====================================================================
                // NATIVE BOOLEAN TRANSPILATION
                // ====================================================================
                else if (transpilation && MatchKeyword(span, "TRUE"))     { matchedWord = "TRUE";                    targetTag = SqlSegmentTag.TrueKeyword; }
                else if (transpilation && MatchKeyword(span, "FALSE"))    { matchedWord = "FALSE";                   targetTag = SqlSegmentTag.FalseKeyword; }

                else if (transpilation && MatchKeyword(span, SqlKeyword.Limit.Value))      { matchedWord = SqlKeyword.Limit.Value;    targetTag = SqlSegmentTag.Paging; }
                else if (transpilation && MatchKeyword(span, SqlKeyword.Returning.Value))  { matchedWord = SqlKeyword.Returning.Value;targetTag = SqlSegmentTag.ReturningKeyword; }
                else if (transpilation && MatchKeyword(span, SqlKeyword.ForUpdate.Value))  { matchedWord = SqlKeyword.ForUpdate.Value;  targetTag = SqlSegmentTag.ForUpdateKeyword; }
                else if (transpilation && MatchKeyword(span, SqlKeyword.ForShare.Value))   { matchedWord = SqlKeyword.ForShare.Value;   targetTag = SqlSegmentTag.ForShareKeyword; }
                
                else if (MatchKeyword(span, "WITH RECURSIVE"))
                {
                    matchedWord = "WITH RECURSIVE";
                    if (text.AsSpan(j + matchedWord.Length).IsWhiteSpace())
                    {
                        int forward = i + 1;
                        while (forward < segments.Count)
                        {
                            if (segments[forward].Value is ISqlRoleable roleableTarget) { roleableTarget.Role = SqlEntityRole.Cte; break; }
                            if (segments[forward].Type == SqlSegmentType.Literal && !string.IsNullOrWhiteSpace(segments[forward].Value?.ToString())) break; 
                            forward++;
                        }
                    }
                }
                else if (MatchKeyword(span, SqlKeyword.With.Value))
                {
                    matchedWord = SqlKeyword.With.Value;
                    if (text.AsSpan(j + matchedWord.Length).IsWhiteSpace())
                    {
                        int forward = i + 1;
                        while (forward < segments.Count)
                        {
                            if (segments[forward].Value is ISqlRoleable roleableTarget) { roleableTarget.Role = SqlEntityRole.Cte; break; }
                            if (segments[forward].Type == SqlSegmentType.Literal && !string.IsNullOrWhiteSpace(segments[forward].Value?.ToString())) break; 
                            forward++;
                        }
                    }
                }
                else if (hasKeywordTags)
                {
                    int wordLen = 0;
                    while (wordLen < span.Length && (char.IsLetterOrDigit(span[wordLen]) || span[wordLen] == '_')) wordLen++;
                    
                    if (wordLen > 0)
                    {
                        var currentWord = span.Slice(0, wordLen).ToString();
                        if (keywordTagsDict!.TryGetValue(currentWord, out targetTags))
                        {
                            matchedWord = currentWord;
                        }
                    }
                }

                if (matchedWord != null)
                {
                    if (targetTag == SqlSegmentTag.InsertKeyword || targetTag == SqlSegmentTag.ReturningKeyword ||
                        targetTag == SqlSegmentTag.CreateKeyword || targetTag == SqlSegmentTag.DropKeyword ||
                        targetTag == SqlSegmentTag.AlterKeyword || targetTag == SqlSegmentTag.TruncateKeyword) state.ForceBaseNamePhase = true;
                    else if (targetTag == SqlSegmentTag.SelectKeyword || targetTag == SqlSegmentTag.SelectDistinctKeyword || 
                             targetTag == SqlSegmentTag.UpdateKeyword || targetTag == SqlSegmentTag.DeleteKeyword || 
                             targetTag == SqlSegmentTag.InsertValuesKeyword || targetTag == SqlSegmentTag.IntoKeyword || targetTag == SqlSegmentTag.ReturningIntoKeyword || 
                             targetTag == SqlSegmentTag.SetKeyword || targetTag == SqlSegmentTag.WhereKeyword ||
                             targetTag == SqlSegmentTag.CallKeyword || targetTag == SqlSegmentTag.UnionAllKeyword ||
                             targetTag == SqlSegmentTag.UnionKeyword || targetTag == SqlSegmentTag.IntersectKeyword ||
                             targetTag == SqlSegmentTag.ExceptKeyword) state.ForceBaseNamePhase = false;

                    if (j > lastSplitIdx) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, text[lastSplitIdx..j], segment.RenderMode, segment.Tags));
                    
                    var keywordSlice = text.AsSpan(j, matchedWord.Length);
                    string keywordText = keywordSlice.Equals(matchedWord.AsSpan(), StringComparison.Ordinal)
                        ? matchedWord
                        : keywordSlice.ToString();

                    if (targetTags != null)
                    {
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, keywordText, null, targetTags));
                    }
                    else
                    {
                        // CRITICAL FIX: Ensure Native Operators bypass parenthesis stripping!
                        bool isOperator = targetTag == SqlSegmentTag.TrueKeyword || 
                                          targetTag == SqlSegmentTag.FalseKeyword || 
                                          targetTag == SqlSegmentTag.ConcatOperator;

                        var appliedTags = targetTag != null && (state.ParenDepth == 0 || isOperator)
                            ? SqlSegmentTag.Single(targetTag)
                            : [];
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, keywordText, null, appliedTags));
                    }
                    
                    state.CurrentKeyword = matchedWord;
                    state.CurrentClauseTag = targetTag;
                    
                    if (matchedWord == SqlKeyword.From.Value || (matchedWord == SqlKeyword.Using.Value && state.ActiveDmlKeyword == SqlKeyword.Delete.Value)) state.FromCount++;
                    else if (
                        matchedWord == SqlKeyword.Update.Value || 
                        matchedWord == SqlKeyword.Delete.Value || 
                        matchedWord == SqlKeyword.Select.Value || 
                        matchedWord == SqlKeyword.SelectDistinct.Value || 
                        matchedWord == SqlKeyword.Insert.Value ||
                        matchedWord == SqlKeyword.Call.Value) 
                    {
                        state.ActiveDmlKeyword = matchedWord;
                        state.FromCount = 0;
                    }

                    j += matchedWord.Length - 1; 
                    lastSplitIdx = j + 1;
                }
            }
        }

        if (lastSplitIdx < text.Length)
        {
            var chunk = lastSplitIdx == 0 ? text : text[lastSplitIdx..];
            var trimmedSpan = chunk.AsSpan().TrimEnd();
            if (trimmedSpan.EndsWith("AS".AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                state.ExpectsAlias = trimmedSpan.Length == 2 || (!char.IsLetterOrDigit(trimmedSpan[^3]) && trimmedSpan[^3] != '_');
                if (state.ExpectsAlias)
                {
                    int asIdx = chunk.LastIndexOf("AS", StringComparison.OrdinalIgnoreCase);
                    string prefix = chunk[..asIdx];
                    if (prefix.Length > 0) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, prefix, segment.RenderMode, segment.Tags));

                    string determinedTag = DetermineAliasTag(state);
                    var asSpan = chunk.AsSpan(asIdx, 2);
                    string asKeyword = asSpan.Equals("AS".AsSpan(), StringComparison.Ordinal) ? "AS" : asSpan.ToString();
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, asKeyword, segment.RenderMode, determinedTag == "ColumnAliasAsKeyword" ? segment.Tags : SqlSegmentTag.Single(determinedTag)));
                    
                    string afterAs = chunk[(asIdx + 2)..];
                    if (afterAs.Length > 0) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, afterAs, segment.RenderMode, segment.Tags));
                }
                else if (lastSplitIdx == 0 && ReferenceEquals(text, segment.Value))
                {
                    state.Refined.Add(segment);
                }
                else state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, chunk, segment.RenderMode, segment.Tags));
            }
            else if (lastSplitIdx == 0 && ReferenceEquals(text, segment.Value))
            {
                state.Refined.Add(segment);
            }
            else state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, chunk, segment.RenderMode, segment.Tags));
        }
    }
}
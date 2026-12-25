using System;
using System.Collections.Generic;
using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

/// <summary>
/// A foundational rewriter that applies core syntax transformations in a single linear pass. 
/// It handles set operations (UNION, EXCEPT), lock hints (FOR UPDATE), and 
/// absorbs target alias bindings (DELETE AS, UPDATE AS).
/// </summary>
public class SqlCoreSyntaxRewriter : ISqlSegmentRewriter
{
    /// <inheritdoc />
    public bool IsApplicable(ISqlPipelineState state) => true;

    private static void SetAlias(object target, string? alias)
    {
        if (target is ISqlAliasable aliasable)
        {
            aliasable.Alias = alias;
        }
    }

    // NEW: Sweeps backward and prunes standalone space segments or trims trailing spaces 
    // from literals right before a table lock hint is injected.
    private static void TrimPrecedingWhitespace(List<SqlSegment> list)
    {
        while (list.Count > 0)
        {
            var last = list[^1];
            if (last.Type == SqlSegmentType.Literal && last.Value is string s)
            {
                if (string.IsNullOrWhiteSpace(s) && !s.Contains('\n') && !s.Contains('\r'))
                {
                    list.RemoveAt(list.Count - 1);
                    continue;
                }
                else
                {
                    var trimmed = s.TrimEnd(' ', '\t');
                    if (trimmed.Length != s.Length)
                    {
                        list[^1] = new SqlSegment(SqlSegmentType.Literal, s[..trimmed.Length], last.RenderMode, last.Tags);
                    }
                    break;
                }
            }
            break;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SqlSegment> Rewrite(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        bool transpile = context.Options.Value.CrossDialectSqlTranspilation;
        bool hasDelete = false, hasUpdate = false, hasDeleteAs = false, hasUpdateAs = false, hasFrom = false;
        bool needsRewrite = false;

        for (int i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            if (s is null) { needsRewrite = true; continue; }

            if (s.Value is SqlInsertValuesFragment or SqlSetFragment or SqlSelectFragment)
                needsRewrite = true;

            var tags = s.Tags;
            if (tags is { Length: > 0 })
            {
                for (int t = 0; t < tags.Length; t++)
                {
                    var tag = tags[t];
                    if (tag == SqlSegmentTag.DeleteKeyword) hasDelete = true;
                    else if (tag == SqlSegmentTag.UpdateKeyword) hasUpdate = true;
                    else if (tag == SqlSegmentTag.FromKeyword) hasFrom = true;
                    else if (tag == SqlSegmentTag.DeleteAsKeyword) { hasDeleteAs = true; needsRewrite = true; }
                    else if (tag == SqlSegmentTag.UpdateAsKeyword) { hasUpdateAs = true; needsRewrite = true; }
                    else if ((transpile && (tag == SqlSegmentTag.OnConflictKeyword || tag == SqlSegmentTag.DoUpdateSetKeyword)) ||
                             tag == SqlSegmentTag.ForUpdateKeyword ||
                             tag == SqlSegmentTag.ForShareKeyword ||
                             tag == SqlSegmentTag.ExceptKeyword ||
                             tag == SqlSegmentTag.IntersectKeyword ||
                             tag == SqlSegmentTag.UnionKeyword ||
                             tag == SqlSegmentTag.UnionAllKeyword)
                    {
                        needsRewrite = true;
                    }
                }
            }

            if (transpile && !needsRewrite && s.Type == SqlSegmentType.Literal && s.Value is string lit &&
                (lit.Contains("ON CONFLICT", StringComparison.OrdinalIgnoreCase) ||
                 lit.Contains("DO UPDATE SET", StringComparison.OrdinalIgnoreCase)))
            {
                needsRewrite = true;
            }
        }

        if ((hasDelete && !hasDeleteAs) || (hasUpdate && !hasUpdateAs && !hasFrom))
        {
            for (int i = 0; i < segments.Count; i++)
            {
                var s = segments[i];
                if (s?.Type == SqlSegmentType.Reference && s.Value is ISqlEntityBase ent && ent is not ISqlQueryFragment)
                {
                    if (ent.Reference != null)
                    {
                        SetAlias(ent.Reference, null);

                        // FIX: Safely strip the fallback alias so the DML base table renders cleanly
                        if (ent.Reference is SqlEntityReference entRef)
                            entRef.FallbackAlias = string.Empty;
                        else if (ent.Reference is SqlReference baseRef)
                            baseRef.FallbackAlias = string.Empty;
                    }
                    break;
                }
            }
        }

        if (!needsRewrite) return segments;

        var rewritten = new List<SqlSegment>(segments.Count);

        bool TryRewriteKeywordFragment<T>(string keyword, SqlSegment segment, int index, out int newIndex) where T : ISqlFragment
        {
            newIndex = index;
            int lookahead = index + 1;
            while (lookahead < segments.Count && segments[lookahead]?.Type == SqlSegmentType.Literal && string.IsNullOrWhiteSpace(segments[lookahead]?.Value as string)) lookahead++;
            if (lookahead < segments.Count && segments[lookahead]?.Value is T)
            {
                if (segment?.Value is string text)
                {
                    int keywordIndex = text.LastIndexOf(keyword, StringComparison.OrdinalIgnoreCase);
                    if (keywordIndex > -1)
                    {
                        rewritten.Add(new SqlSegment(SqlSegmentType.Literal, text[..keywordIndex]));
                        newIndex = lookahead - 1;
                        return true;
                    }
                }
                newIndex = lookahead - 1;
                return true; 
            }
            return false;
        }

        for (int i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            if (segment == null) continue;
            
            if (transpile && (segment.HasTag(SqlSegmentTag.OnConflictKeyword) || (segment.Type == SqlSegmentType.Literal && segment.Value is string s1 && s1.Contains("ON CONFLICT", StringComparison.OrdinalIgnoreCase))))
            {
                if (segment.Value is string text)
                {
                    string clean = segment.HasTag(SqlSegmentTag.OnConflictKeyword) ? (text.EndsWith(" ") ? text[..^1] : text) : text;
                    if (segment.HasTag(SqlSegmentTag.OnConflictKeyword) && !clean.EndsWith('(')) clean += " (";
                    rewritten.Add(new SqlSegment(SqlSegmentType.Literal, clean));
                    continue;
                }
            }
            else if (transpile && (segment.HasTag(SqlSegmentTag.DoUpdateSetKeyword) || (segment.Type == SqlSegmentType.Literal && segment.Value is string s2 && s2.Contains("DO UPDATE SET", StringComparison.OrdinalIgnoreCase))))
            {
                if (segment.Value is string text)
                {
                    string clean = segment.HasTag(SqlSegmentTag.DoUpdateSetKeyword) && !text.TrimStart().StartsWith(')') ? ")\n" + text.TrimStart() : text;
                    rewritten.Add(new SqlSegment(SqlSegmentType.Literal, clean));
                    continue;
                }
            }
            else if (segment.HasTag(SqlSegmentTag.ForUpdateKeyword) && segment.Value is string updateText)
            {
                TrimPrecedingWhitespace(rewritten);
                int idx = updateText.IndexOf("FOR UPDATE", StringComparison.OrdinalIgnoreCase);
                if (idx > -1)
                {
                    var leading = updateText[..idx].TrimEnd(' ', '\t');
                    if (leading.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, leading));
                    
                    rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlLockFragment(SqlLockMode.Update)));
                    
                    var trailing = updateText[(idx + 10)..];
                    if (trailing.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, trailing));
                    continue;
                }
            }
            else if (segment.HasTag(SqlSegmentTag.ForShareKeyword) && segment.Value is string shareText)
            {
                TrimPrecedingWhitespace(rewritten);
                int idx = shareText.IndexOf("FOR SHARE", StringComparison.OrdinalIgnoreCase);
                if (idx > -1)
                {
                    var leading = shareText[..idx].TrimEnd(' ', '\t');
                    if (leading.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, leading));
                    
                    rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlLockFragment(SqlLockMode.Share)));
                    
                    var trailing = shareText[(idx + 9)..];
                    if (trailing.Length > 0) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, trailing));
                    continue;
                }
            }
            else if (segment.HasTag(SqlSegmentTag.ExceptKeyword) || segment.HasTag(SqlSegmentTag.IntersectKeyword) || segment.HasTag(SqlSegmentTag.UnionKeyword) || segment.HasTag(SqlSegmentTag.UnionAllKeyword))
            {
                var op = SqlSetOperator.Union;
                if (segment.HasTag(SqlSegmentTag.ExceptKeyword)) op = SqlSetOperator.Except;
                else if (segment.HasTag(SqlSegmentTag.IntersectKeyword)) op = SqlSetOperator.Intersect;
                else if (segment.HasTag(SqlSegmentTag.UnionAllKeyword)) op = SqlSetOperator.UnionAll;

                if (rewritten.Count > 0 && rewritten[^1]?.Value is ISqlFragment left && i + 1 < segments.Count && segments[i + 1]?.Value is ISqlFragment right)
                {
                    rewritten[^1] = new SqlSegment(SqlSegmentType.Raw, new SqlSetOperationFragment(left, right, op));
                    i++; continue; 
                }
            }

            if (segment.HasTag(SqlSegmentTag.DeleteAsKeyword))
            {
                int delIdx = -1, targetIdx = -1;
                for (int j = rewritten.Count - 1; j >= 0; j--)
                {
                    if (delIdx == -1 && rewritten[j].HasTag(SqlSegmentTag.DeleteKeyword)) delIdx = j;
                    if (targetIdx == -1 && rewritten[j].Type == SqlSegmentType.Reference && rewritten[j].Value is ISqlEntityBase) targetIdx = j;
                    if (delIdx != -1 && targetIdx != -1) break;
                }

                if (delIdx > -1 && targetIdx > delIdx)
                {
                    var targetEntity = (ISqlEntityBase)rewritten[targetIdx].Value!;
                    if (targetEntity is not ISqlQueryFragment && !context.Dialect.SupportedFeatures.Contains(SqlFeature.DeleteAs)) 
                        throw new SqlDialectException(context.Dialect.Kind.ToString(), "DELETE AS");

                    string delText = rewritten[delIdx].Value?.ToString() ?? "";
                    int deleteKeywordIdx = delText.LastIndexOf("DELETE", StringComparison.OrdinalIgnoreCase);
                    string prefix = deleteKeywordIdx > 0 ? delText[..deleteKeywordIdx] : "";

                    rewritten.RemoveRange(delIdx, rewritten.Count - delIdx);
                    if (!string.IsNullOrEmpty(prefix)) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, prefix));

                    rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlDeleteAsFragment(targetEntity)));
                    
                    int lookahead = i + 1;
                    while (lookahead < segments.Count && segments[lookahead]?.Type == SqlSegmentType.Literal && string.IsNullOrWhiteSpace(segments[lookahead]?.Value as string)) lookahead++;
                    if (lookahead < segments.Count) lookahead++;
                    i = lookahead - 1;
                    continue;
                }
                else if (!context.Dialect.SupportedFeatures.Contains(SqlFeature.DeleteAs))
                {
                    throw new SqlDialectException(context.Dialect.Kind.ToString(), "DELETE AS");
                }
            }
            else if (segment.HasTag(SqlSegmentTag.UpdateAsKeyword))
            {
                int localUpdateIdx = -1, targetIdx = -1;
                for (int j = rewritten.Count - 1; j >= 0; j--)
                {
                    if (localUpdateIdx == -1 && rewritten[j].HasTag(SqlSegmentTag.UpdateKeyword)) localUpdateIdx = j;
                    if (targetIdx == -1 && rewritten[j].Type == SqlSegmentType.Reference && rewritten[j].Value is ISqlEntityBase) targetIdx = j;
                    if (localUpdateIdx != -1 && targetIdx != -1) break;
                }

                if (localUpdateIdx > -1 && targetIdx > localUpdateIdx)
                {
                    var targetEntity = (ISqlEntityBase)rewritten[targetIdx].Value!;
                    if (targetEntity is not ISqlQueryFragment && !context.Dialect.SupportedFeatures.Contains(SqlFeature.UpdateAs)) 
                        throw new SqlDialectException(context.Dialect.Kind.ToString(), "UPDATE AS");

                    string updateText = rewritten[localUpdateIdx].Value?.ToString() ?? "";
                    int updateKeywordIdx = updateText.LastIndexOf("UPDATE", StringComparison.OrdinalIgnoreCase);
                    string prefix = updateKeywordIdx > 0 ? updateText[..updateKeywordIdx] : "";

                    rewritten.RemoveRange(localUpdateIdx, rewritten.Count - localUpdateIdx);
                    if (!string.IsNullOrEmpty(prefix)) rewritten.Add(new SqlSegment(SqlSegmentType.Literal, prefix));

                    rewritten.Add(new SqlSegment(SqlSegmentType.Raw, new SqlUpdateAsFragment(targetEntity)));
                    
                    int lookahead = i + 1;
                    while (lookahead < segments.Count && segments[lookahead]?.Type == SqlSegmentType.Literal && string.IsNullOrWhiteSpace(segments[lookahead]?.Value as string)) lookahead++;
                    if (lookahead < segments.Count) lookahead++; 
                    i = lookahead - 1;
                    continue;
                }
                else if (!context.Dialect.SupportedFeatures.Contains(SqlFeature.UpdateAs))
                {
                    throw new SqlDialectException(context.Dialect.Kind.ToString(), "UPDATE AS");
                }
            }

            bool rewrittenKeyword = false;
            if (segment.Tags != null)
            {
                foreach (var tag in segment.Tags)
                {
                    if (tag == SqlSegmentTag.InsertValuesKeyword) { rewrittenKeyword = TryRewriteKeywordFragment<SqlInsertValuesFragment>("VALUES", segment, i, out i); break; }
                    if (tag == SqlSegmentTag.SetKeyword) { rewrittenKeyword = TryRewriteKeywordFragment<SqlSetFragment>("SET", segment, i, out i); break; }
                    if (tag == SqlSegmentTag.SelectKeyword) { rewrittenKeyword = TryRewriteKeywordFragment<SqlSelectFragment>("SELECT", segment, i, out i); break; }
                    if (tag == SqlSegmentTag.SelectDistinctKeyword) { rewrittenKeyword = TryRewriteKeywordFragment<SqlSelectFragment>("SELECT DISTINCT", segment, i, out i); break; }
                }
            }
            
            if (rewrittenKeyword) continue;

            rewritten.Add(segment);
        }

        return rewritten;
    }
}
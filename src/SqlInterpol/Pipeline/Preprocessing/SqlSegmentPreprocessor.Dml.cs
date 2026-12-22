using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

public partial class SqlSegmentPreprocessor
{
    /// <summary>
    /// Evaluates DML structural contexts (like INSERT column lists) and delegates to standard target tracking.
    /// </summary>
    private bool ProcessDmlContext(ref SqlSegment segment, IReadOnlyList<SqlSegment> originalSegments, int currentIndex, SqlPreprocessorState state)
    {
        // 1. Structural Analysis: Auto-Detect INSERT INTO (...) column lists, ON CONFLICT target columns,
        //    and DO UPDATE SET left-hand-side assignment target columns.
        if (segment.Value is SqlColumnReferenceBase && segment.RenderMode == null)
        {
            if (IsInInsertColumnList(state.Refined) ||
                IsInUpsertUnqualifiedColumnContext(state.Refined, originalSegments, currentIndex))
            {
                // Permanently bake the RenderMode into the segment
                segment = new SqlSegment(segment.Type, segment.Value, SqlRenderMode.BaseName, segment.Tags);
            }
        }

        // 2. Delegate to standard target tracking
        return ProcessTargetTracking(segment, originalSegments, state);
    }

    private static bool IsInUpsertUnqualifiedColumnContext(
        List<SqlSegment> refined,
        IReadOnlyList<SqlSegment> originalSegments,
        int currentIndex)
    {
        // Case A: ON CONFLICT {{col}} or ON CONFLICT ({{col1}}, {{col2}})
        for (int idx = refined.Count - 1; idx >= 0; idx--)
        {
            var prev = refined[idx];
            if (prev.Type == SqlSegmentType.Projection) continue;

            if (prev.Type == SqlSegmentType.Literal && prev.Value is string lit)
            {
                var span = lit.AsSpan().TrimEnd();
                while (span.Length > 0 && (span[^1] == '(' || span[^1] == ',' || char.IsWhiteSpace(span[^1])))
                    span = span[..^1];

                if (span.Length == 0) continue;

                if (span.Length >= 11 &&
                    span[^11..].Equals("ON CONFLICT".AsSpan(), StringComparison.OrdinalIgnoreCase) &&
                    (span.Length == 11 || (!char.IsLetterOrDigit(span[^12]) && span[^12] != '_')))
                {
                    return true;
                }
            }
            break;
        }

        // Case B: UPDATE ... SET {{col}} = ... or DO UPDATE SET {{col}} = ...
        // Must immediately follow SET or a top-level assignment comma ',' and immediately precede '='.
        bool precedesEquals = false;
        for (int fwd = currentIndex + 1; fwd < originalSegments.Count; fwd++)
        {
            var next = originalSegments[fwd];
            if (next.Type == SqlSegmentType.Literal && next.Value is string nextLit)
            {
                if (string.IsNullOrWhiteSpace(nextLit)) continue;
                var trimmed = nextLit.AsSpan().TrimStart();
                precedesEquals = trimmed.StartsWith("=") && (trimmed.Length == 1 || trimmed[1] != '=');
            }
            break;
        }

        if (!precedesEquals) return false;

        bool followsSetOrComma = false;
        for (int back = refined.Count - 1; back >= 0; back--)
        {
            var prevSeg = refined[back];
            if (prevSeg.Type == SqlSegmentType.Literal && prevSeg.Value is string prevLit)
            {
                if (string.IsNullOrWhiteSpace(prevLit)) continue;
                if (prevSeg.HasTag(SqlSegmentTag.SetKeyword) || prevSeg.HasTag(SqlSegmentTag.DoUpdateSetKeyword))
                {
                    followsSetOrComma = true;
                }
                else
                {
                    var pTrim = prevLit.AsSpan().TrimEnd();
                    followsSetOrComma = pTrim.EndsWith(",") ||
                        (pTrim.Length >= 3 &&
                         pTrim[^3..].Equals("SET".AsSpan(), StringComparison.OrdinalIgnoreCase) &&
                         (pTrim.Length == 3 || (!char.IsLetterOrDigit(pTrim[^4]) && pTrim[^4] != '_')));
                }
            }
            break;
        }

        if (!followsSetOrComma) return false;

        int parenDepth = 0;
        for (int idx = refined.Count - 1; idx >= 0; idx--)
        {
            var prev = refined[idx];
            if (prev.Type == SqlSegmentType.Literal && prev.Value is string pText)
            {
                for (int c = pText.Length - 1; c >= 0; c--)
                {
                    if (pText[c] == ')') parenDepth++;
                    else if (pText[c] == '(') parenDepth--;
                }
            }

            if (parenDepth != 0) continue;

            if (prev.HasTag(SqlSegmentTag.WhereKeyword) ||
                prev.HasTag(SqlSegmentTag.FromKeyword) ||
                prev.HasTag(SqlSegmentTag.ReturningKeyword))
            {
                return false;
            }

            if (prev.HasTag(SqlSegmentTag.DoUpdateSetKeyword) || prev.HasTag(SqlSegmentTag.SetKeyword))
                return true;
        }

        return false;
    }

    private bool ProcessTargetTracking(SqlSegment segment, IReadOnlyList<SqlSegment> segments, SqlPreprocessorState state)
    {
        // 🌟 FIX: Promote dynamic/raw columns to Projections and register as the 
        // active aliasable target so Lexer AS queries can attach natively!
        if (segment.Value is SqlDynamicColumnFragment dynCol)
        {
            var colRef = ResolveDynamicColumn(dynCol, segments, state.Context);
            var mode = segment.RenderMode ?? (state.ForceBaseNamePhase ? SqlRenderMode.BaseName : null);
            state.Refined.Add(new SqlSegment(SqlSegmentType.Projection, colRef, mode, segment.Tags));
            state.LastAliasableTarget = colRef;
            return true;
        }

        if (segment.Value is SqlColumnReferenceBase colRefBase)
        {
            var mode = segment.RenderMode ?? (state.ForceBaseNamePhase ? SqlRenderMode.BaseName : null);
            state.Refined.Add(new SqlSegment(SqlSegmentType.Projection, colRefBase, mode, segment.Tags));
            state.LastAliasableTarget = colRefBase;
            return true;
        }

        if (segment.Value is ISqlProjection projection)
        {
            var mode = segment.RenderMode ?? (state.ForceBaseNamePhase ? SqlRenderMode.BaseName : null);
            state.Refined.Add(new SqlSegment(SqlSegmentType.Projection, projection, mode, segment.Tags));
            if (projection is ISqlAliasable aliasable) state.LastAliasableTarget = aliasable;
            return true;
        }

        if (segment.Value is SqlDynamicOrderFragment dynOrder)
        {
            var colRef = ResolveDynamicColumn(dynOrder.Column, segments, state.Context);
            var resolvedFragment = dynOrder.Direction.HasValue ? new SqlOrderFragment(colRef, dynOrder.Direction.Value) : new SqlOrderFragment(colRef);
            state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, resolvedFragment, segment.RenderMode, segment.Tags));
            return true;
        }

        if (segment.Value is ISqlExpandable expandable)
        {
            if (state.ActiveEntityTarget == null)
                throw new InvalidOperationException($"Cannot expand DTO '{expandable.DtoType.Name}': No active entity target found in the current statement (e.g., missing INSERT INTO {{entity}}).");

            var meta = SqlMetadataRegistry.GetMetadata(state.ActiveEntityTarget.ModelType);
            var props = SqlMetadataRegistry.GetDtoProperties(expandable.DtoType);
            var dialect = state.Context.Dialect;

            var cols = new List<string>();
            var argNames = new List<string>();

            // Detect Context (INSERT vs UPDATE)
            bool isUpdateContext = state.ActiveDmlKeyword == SqlKeyword.Update.Value || state.CurrentClauseTag == SqlSegmentTag.SetKeyword;

            foreach (var prop in props)
            {
                // Optionally skip Primary Keys if we are expanding an UPDATE SET clause
                if (isUpdateContext && expandable.KeyProperties.Contains(prop.Name)) continue;

                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey != null)
                {
                    cols.Add(dialect.QuoteIdentifier(meta.Columns[matchingKey]));
                    argNames.Add(prop.Name);
                }
            }

            if (cols.Count == 0) 
                throw new InvalidOperationException($"No matching columns found between {state.ActiveEntityTarget.ModelType.Name} and {expandable.DtoType.Name}.");

            if (isUpdateContext)
            {
                // Expands into: Col1 = @p1, Col2 = @p2
                for (int c = 0; c < cols.Count; c++)
                {
                    if (c > 0) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, ", "));
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, $"{cols[c]} = "));
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlArgumentFragment(argNames[c])));
                }
            }
            else
            {
                // Look-back to detect if the user explicitly typed the VALUES keyword
                int valuesIndex = -1;
                bool hasExplicitColumns = false;

                for (int i = state.Refined.Count - 1; i >= 0; i--)
                {
                    if (state.Refined[i].HasTag(SqlSegmentTag.InsertValuesKeyword))
                    {
                        valuesIndex = i;
                        
                        // Check if they also explicitly provided a column list like: (Id) VALUES
                        for (int j = i - 1; j >= 0; j--)
                        {
                            if (state.Refined[j].Type == SqlSegmentType.Literal)
                            {
                                var text = (string)state.Refined[j].Value!;
                                if (string.IsNullOrWhiteSpace(text)) continue;

                                if (text.TrimEnd().EndsWith(")")) hasExplicitColumns = true;
                                break;
                            }
                            if (state.Refined[j].Type != SqlSegmentType.Literal) break;
                        }
                        break;
                    }
                    
                    if (state.Refined[i].Type != SqlSegmentType.Literal || !string.IsNullOrWhiteSpace((string)state.Refined[i].Value!))
                    {
                        break;
                    }
                }

                if (valuesIndex >= 0)
                {
                    if (!hasExplicitColumns)
                    {
                        // Segment Injection: Safely drop the column list right BEFORE the VALUES keyword!
                        state.Refined.Insert(valuesIndex, new SqlSegment(SqlSegmentType.Literal, $"({string.Join(", ", cols)}){Environment.NewLine}"));
                    }
                    
                    // At the current position (AFTER the VALUES keyword), drop the parameter holes
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, "("));
                    for (int c = 0; c < argNames.Count; c++)
                    {
                        if (c > 0) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, ", "));
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlArgumentFragment(argNames[c])));
                    }
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, ")"));
                }
                else
                {
                    // Fallback: The user didn't write VALUES, so generate both automatically
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, $"({string.Join(", ", cols)}){Environment.NewLine}{SqlKeyword.Values.Value} ("));
                    for (int c = 0; c < argNames.Count; c++)
                    {
                        if (c > 0) state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, ", "));
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlArgumentFragment(argNames[c])));
                    }
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Literal, ")"));
                }
            }

            return true;
        }

        if (segment.Value is ISqlEntityBase structuralEntity1)
        {
            state.ActiveEntityTarget = structuralEntity1;
            state.LastAliasableTarget = structuralEntity1;
            state.LastEntityRef = structuralEntity1.Reference;
        }
        else if (segment.Type == SqlSegmentType.Projection)
        {
            state.LastAliasableTarget = segment.Value as ISqlAliasable ?? segment.Value;
            var mode = segment.RenderMode ?? (state.ForceBaseNamePhase ? SqlRenderMode.BaseName : null);
            state.Refined.Add(new SqlSegment(segment.Type, segment.Value, mode, segment.Tags));
            return true;
        }
        else if (segment.Value is ISqlDeclaration decl)
        {
            state.ActiveEntityTarget = decl.Entity;
            state.LastAliasableTarget = decl.Entity;
            state.LastEntityRef = decl.Entity.Reference;
        }

        return false;
    }

    private static bool IsInInsertColumnList(IReadOnlyList<SqlSegment> refinedSegments)
    {
        for (int i = refinedSegments.Count - 1; i >= 0; i--)
        {
            if (refinedSegments[i].Type == SqlSegmentType.Literal && refinedSegments[i].Value is string text)
            {
                if (string.IsNullOrWhiteSpace(text)) continue;

                if (ContainsKeyword(text, SqlKeyword.Values.Value) || 
                    ContainsKeyword(text, SqlKeyword.Select.Value) || 
                    ContainsKeyword(text, SqlKeyword.Set.Value) || 
                    ContainsKeyword(text, SqlKeyword.Update.Value) || 
                    ContainsKeyword(text, SqlKeyword.From.Value))
                {
                    return false;
                }

                if (ContainsKeyword(text, SqlKeyword.Insert.Value))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
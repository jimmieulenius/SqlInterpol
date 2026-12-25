using System.Collections;
using SqlInterpol.Configuration;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

public partial class SqlSegmentPreprocessor
{
    private bool ProcessUnresolved(SqlSegment segment, IReadOnlyList<SqlSegment> segments, SqlPreprocessorState state)
    {
        // Wrapped parameters (db.Parameter(...) / db.ParameterOut<T>()) carry explicit ClrType + Metadata and are guaranteed scalars.
        if (segment.Type == SqlSegmentType.Parameter && segment.ClrType is not null)
        {
            string key = state.Context is ISqlContextInternal internalCtx
                ? internalCtx.AddParameter(segment.Value, segment.ClrType, segment.Metadata)
                : state.Context.AddParameter(segment.Value, segment.ClrType);
            state.Refined.Add(new SqlSegment(SqlSegmentType.Parameter, key, segment.RenderMode, segment.Tags));
            return true;
        }

        if (segment.Type != SqlSegmentType.Unresolved) return false;
        var value = segment.Value;
        
        ISqlEntityBase? entity = value as ISqlEntityBase;
        if (value is ISqlDeclaration declaration)
        {
            entity = declaration.Entity;
        }

        if (entity != null)
        {
            if (string.Equals(state.CurrentKeyword, SqlKeyword.Select.Value, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(state.CurrentKeyword, SqlKeyword.SelectDistinct.Value, StringComparison.OrdinalIgnoreCase))
            {
                var entityMeta = SqlMetadataRegistry.GetMetadata(entity.ModelType);
                var columns = new List<ISqlFragment>(entityMeta.Columns.Count);
                
                var sortedCols = entityMeta.Columns.OrderBy(c => c.Key.Name).ToList();

                foreach (var col in sortedCols)
                {
                    var memberType = col.Key.PropertyType; 
                    if (memberType.IsClass && memberType != typeof(string) && memberType != typeof(byte[])) continue;
                    columns.Add(new SqlColumnReference(entity.Reference, col.Value, col.Key.Name, col.Key.PropertyType));
                }

                state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlSelectFragment(columns, isDistinct: string.Equals(state.CurrentKeyword, SqlKeyword.SelectDistinct.Value, StringComparison.OrdinalIgnoreCase))));
                return true;
            }
            var mode = segment.RenderMode;
            if (state.ForceBaseNamePhase &&
                (mode == null ||
                 (mode == SqlRenderMode.Declaration &&
                  state.CurrentClauseTag is SqlSegmentTag.CreateKeyword or SqlSegmentTag.DropKeyword or SqlSegmentTag.AlterKeyword or SqlSegmentTag.TruncateKeyword)))
            {
                mode = SqlRenderMode.BaseName;
            }
            state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, entity, mode, segment.Tags));
            return true;
        }

        if (value is ISqlExpandable expandable)
        {
            if (state.ActiveEntityTarget == null) throw new InvalidOperationException("Sql.Expand requires an active entity context.");
            
            var entityMeta = SqlMetadataRegistry.GetMetadata(state.ActiveEntityTarget.ModelType);
            var dtoProps = SqlMetadataRegistry.GetDtoProperties(expandable.DtoType);
            var assignments = new List<ISqlAssignmentFragment>(dtoProps.Length);
            bool isSetClause = string.Equals(state.CurrentKeyword, SqlKeyword.Set.Value, StringComparison.OrdinalIgnoreCase);

            var sortedDtoProps = dtoProps.OrderBy(p => {
                var m = entityMeta.Columns.Keys.FirstOrDefault(k => k.Name == p.Name);
                return m != null ? entityMeta.Columns[m] : p.Name;
            }).ToArray();

            foreach (var prop in sortedDtoProps)
            {
                if (isSetClause && expandable.KeyProperties.Contains(prop.Name)) continue;
                var entityMember = entityMeta.Columns.Keys.FirstOrDefault(k => k.Name == prop.Name);

                if (entityMember != null)
                {
                    var colRef = new SqlColumnReference(state.ActiveEntityTarget.Reference, entityMeta.Columns[entityMember], prop.Name, entityMember.PropertyType);
                    assignments.Add(new SqlAssignmentFragment(colRef, Sql.Arg(prop.Name), prop.PropertyType));
                }
            }

            if (isSetClause) state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, new SqlSetFragment(assignments)));
            else if (string.Equals(state.CurrentKeyword, SqlKeyword.Select.Value, StringComparison.OrdinalIgnoreCase) || string.Equals(state.CurrentKeyword, SqlKeyword.SelectDistinct.Value, StringComparison.OrdinalIgnoreCase))
            {
                var columns = assignments.Select(a => (ISqlFragment)a.Reference).ToList();
                state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlSelectFragment(columns, isDistinct: string.Equals(state.CurrentKeyword, SqlKeyword.SelectDistinct.Value, StringComparison.OrdinalIgnoreCase))));
            }
            else state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, new SqlInsertValuesFragment(assignments)));
            
            return true;
        }

        if (value != null && value.GetType().IsClass && value is not string && value is not byte[] && value is not ISqlFragment)
        {
            bool isIterable = value is IEnumerable && value is not byte[];
            bool isInsertContext = string.Equals(state.ActiveDmlKeyword, SqlKeyword.Insert.Value, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(state.CurrentKeyword, SqlKeyword.Insert.Value, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(state.CurrentKeyword, SqlKeyword.Into.Value, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(state.CurrentKeyword, SqlKeyword.Values.Value, StringComparison.OrdinalIgnoreCase);
            bool isSetContext = string.Equals(state.CurrentKeyword, SqlKeyword.Set.Value, StringComparison.OrdinalIgnoreCase);

            if (!isIterable || isInsertContext)
            {
                if (isSetContext)
                {
                    if (state.ActiveEntityTarget == null) throw new InvalidOperationException($"DTO context missing for target mapping.");
                    var assignments = Sql.BuildAssignments(state.ActiveEntityTarget, value, state.Context);
                    foreach (var a in assignments) if (a is ISqlParameterGenerator gen) gen.GenerateParameters(state.Context);
                    state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, new SqlSetFragment(assignments), segment.RenderMode, segment.Tags));
                    return true;
                }
                else if (isInsertContext)
                {
                    if (state.ActiveEntityTarget == null) throw new InvalidOperationException($"DTO context missing for target mapping.");
                    if (isIterable)
                    {
                        var bulkAssignments = new List<IReadOnlyList<ISqlAssignmentFragment>>();
                        foreach (var item in (IEnumerable)value)
                        {
                            var itemAssignments = Sql.BuildAssignments(state.ActiveEntityTarget, item, state.Context);
                            foreach (var a in itemAssignments) if (a is ISqlParameterGenerator gen) gen.GenerateParameters(state.Context);
                            bulkAssignments.Add(itemAssignments);
                        }
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, new SqlInsertValuesFragment(bulkAssignments), segment.RenderMode, segment.Tags));
                    }
                    else
                    {
                        var assignments = Sql.BuildAssignments(state.ActiveEntityTarget, value, state.Context);
                        foreach (var a in assignments) if (a is ISqlParameterGenerator gen) gen.GenerateParameters(state.Context);
                        state.Refined.Add(new SqlSegment(SqlSegmentType.Reference, new SqlInsertValuesFragment(assignments), segment.RenderMode, segment.Tags));
                    }
                    return true;
                }
            }
        }

        if (value is IEnumerable databaseIterable && value is not string && value is not byte[])
        {
            int estimatedCount = databaseIterable is ICollection collection ? collection.Count : 4;
            bool isFragmentCollection = false;
            foreach (var element in databaseIterable)
            {
                if (element is ISqlFragment) { isFragmentCollection = true; break; }
                if (element != null) break;
            }

            if (isFragmentCollection)
            {
                var fragments = new List<ISqlFragment>(estimatedCount);
                foreach (var element in databaseIterable)
                {
                    if (element is ISqlFragment frag)
                    {
                        if (frag is SqlDynamicOrderFragment innerDynOrder)
                        {
                            var colRef = ResolveDynamicColumn(innerDynOrder.Column, segments, state.Context);
                            fragments.Add(innerDynOrder.Direction.HasValue ? new SqlOrderFragment(colRef, innerDynOrder.Direction.Value) : new SqlOrderFragment(colRef));
                        }
                        else if (frag is SqlDynamicColumnFragment innerDynCol)
                        {
                            fragments.Add(ResolveDynamicColumn(innerDynCol, segments, state.Context));
                        }
                        else fragments.Add(frag);
                    }
                }
                
                state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlCollectionFragment(fragments), segment.RenderMode, segment.Tags));
                return true;
            }

            var elementClrType = TryGetEnumerableElementType(segment.ClrType ?? databaseIterable.GetType());
            var parameterizedKeys = new List<string>(estimatedCount);
            foreach (var element in databaseIterable)
            {
                parameterizedKeys.Add(state.Context.AddParameter(element, elementClrType ?? element?.GetType() ?? typeof(object)));
            }
            state.Refined.Add(new SqlSegment(SqlSegmentType.Raw, new SqlRawCollectionFragment(parameterizedKeys), segment.RenderMode, segment.Tags));
            return true;
        }

        var clrType = value is byte[] ? typeof(byte[])
            : value is string ? typeof(string)
            : segment.ClrType ?? value?.GetType() ?? typeof(object);
        string registeredParamKey = state.Context is ISqlContextInternal scalarCtx
            ? scalarCtx.AddParameter(value, clrType, segment.Metadata)
            : state.Context.AddParameter(value, clrType);
        state.Refined.Add(new SqlSegment(SqlSegmentType.Parameter, registeredParamKey, segment.RenderMode, segment.Tags));
        return true;
    }

    private static Type? TryGetEnumerableElementType(Type? type)
    {
        if (type is null || type == typeof(string)) return null;
        if (type.IsArray) return type.GetElementType();
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            return type.GetGenericArguments()[0];

        foreach (var iface in type.GetInterfaces())
        {
            if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                return iface.GetGenericArguments()[0];
        }

        return null;
    }
}

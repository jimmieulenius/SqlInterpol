using System.Collections.Concurrent;
using System.Text;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol.Execution;

/// <summary>
/// Globally caches auto-generated, dialect-specific CRUD templates.
/// </summary>
internal static class SqlCrudTemplateCache
{
    private static readonly ConcurrentDictionary<(Type, Type, Type, string), ISqlTemplate> _insertCache = new();
    private static readonly ConcurrentDictionary<(Type, Type, Type, string, string), ISqlTemplate> _updateCache = new();
    private static readonly ConcurrentDictionary<(Type, Type, Type, string, string), ISqlTemplate> _deleteCache = new();
    private static readonly ConcurrentDictionary<(Type, Type, Type, string, string), ISqlTemplate> _upsertCache = new();

    private static string GetDialectCacheKey(ISqlDialect dialect) =>
        string.Concat(dialect.Kind.Value, "|", dialect.OpenQuote, "|", dialect.CloseQuote, "|", dialect.ParameterPrefix);

    private static Type UnwrapType(Type type)
    {
        if (type == typeof(string)) return type;
        if (type.IsArray) return type.GetElementType()!;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)) return type.GetGenericArguments()[0];
        
        var ienum = type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        if (ienum != null) return ienum.GetGenericArguments()[0];
        
        return type;
    }

    public static ISqlTemplate GetInsertTemplate<TEntity, TDto>(ISqlDialect dialect)
    {
        Type dtoType = UnwrapType(typeof(TDto));
        return _insertCache.GetOrAdd((typeof(TEntity), dtoType, dialect.GetType(), GetDialectCacheKey(dialect)), _ =>
        {
            var meta = SqlMetadataRegistry.GetMetadata<TEntity>();
            var props = SqlMetadataRegistry.GetDtoProperties(dtoType);
            var getters = SqlMetadataRegistry.GetArgumentGetters(dtoType);

            var table = new SqlTable<TEntity>(meta.Name, meta.Schema, alias: null);

            var columns = new List<(SqlRawColumnReference ColRef, Func<object, object?> Extractor, Type ClrType)>();
            foreach (var prop in props)
            {
                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey == null) continue;
                columns.Add((new SqlRawColumnReference(table.Reference, meta.Columns[matchingKey]), getters[prop.Name], prop.PropertyType));
            }

            var assignments = columns.Select(c => (ISqlAssignmentFragment)new SqlAssignmentFragment(c.ColRef, null, c.ClrType)).ToList();
            var insertFragment = new SqlInsertValuesFragment(assignments);

            var segments = new List<SqlSegment>
            {
                new(SqlSegmentType.Literal, "INSERT INTO ", null, SqlSegmentTag.InsertKeyword),
                new(SqlSegmentType.Reference, table, null, SqlSegmentTag.InsertTarget),
                new(SqlSegmentType.Literal, " "),
                new(SqlSegmentType.Raw, insertFragment)
            };

            var options = SqlInterpolOptions.GetOptions(dialect);
            var formatString = RenderSegmentsToFormatString(segments, dialect, options);

            var splitMarker = $"{Environment.NewLine}{SqlKeyword.Values.Value} ";
            var splitIdx = formatString.LastIndexOf(splitMarker, StringComparison.OrdinalIgnoreCase);

            string insertPrefix, rowFormat;
            if (splitIdx >= 0)
            {
                insertPrefix = formatString[..splitIdx];
                rowFormat    = formatString[(splitIdx + splitMarker.Length)..];
            }
            else
            {
                insertPrefix = formatString;
                rowFormat    = "(" + string.Join(", ", Enumerable.Range(0, columns.Count).Select(i => $"{{{i}}}")) + ")";
            }

            var extractors = columns.Select(c => c.Extractor).ToList();
            var columnTypes = columns.Select(c => c.ClrType).ToArray();
            return new SqlBulkTemplate(insertPrefix, rowFormat, item =>
            {
                var vals = new object?[extractors.Count];
                for (int i = 0; i < extractors.Count; i++) vals[i] = extractors[i](item!);
                return vals;
            }, columnTypes: columnTypes);
        });
    }

    public static ISqlTemplate GetUpdateTemplate<TEntity, TDto>(ISqlDialect dialect, string[] keyProperties)
    {
        Type dtoType = UnwrapType(typeof(TDto));
        var cacheKey = (typeof(TEntity), dtoType, dialect.GetType(), GetDialectCacheKey(dialect), string.Join("|", keyProperties));

        return _updateCache.GetOrAdd(cacheKey, _ =>
        {
            var meta = SqlMetadataRegistry.GetMetadata<TEntity>();
            var props = SqlMetadataRegistry.GetDtoProperties(dtoType);
            var getters = SqlMetadataRegistry.GetArgumentGetters(dtoType);
            var keySet = new HashSet<string>(keyProperties, StringComparer.OrdinalIgnoreCase);

            var table = new SqlTable<TEntity>(meta.Name, meta.Schema, alias: null);

            var setColumns = new List<(SqlRawColumnReference ColRef, Func<object, object?> Extractor, Type ClrType)>();
            foreach (var prop in props.Where(p => !keySet.Contains(p.Name)))
            {
                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey == null) continue;
                setColumns.Add((new SqlRawColumnReference(table.Reference, meta.Columns[matchingKey]), getters[prop.Name], prop.PropertyType));
            }

            var whereColumns = new List<(SqlRawColumnReference ColRef, Func<object, object?> Extractor, Type ClrType)>();
            foreach (var keyName in keyProperties)
            {
                var prop = props.FirstOrDefault(p => p.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase));
                if (prop == null) continue;
                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey == null) continue;
                whereColumns.Add((new SqlRawColumnReference(table.Reference, meta.Columns[matchingKey]), getters[prop.Name], prop.PropertyType));
            }

            if (setColumns.Count == 0) throw new InvalidOperationException($"No updatable columns found for {dtoType.Name}.");
            if (whereColumns.Count == 0) throw new InvalidOperationException($"No key columns defined for UPDATE on {typeof(TEntity).Name}.");

            var setFragment = new SqlSetFragment(
                setColumns.Select(c => (ISqlAssignmentFragment)new SqlAssignmentFragment(c.ColRef, null, c.ClrType)));

            var whereAssignments = whereColumns
                .Select(c => new SqlAssignmentFragment(c.ColRef, null, c.ClrType)).ToList();

            var segments = new List<SqlSegment>
            {
                new(SqlSegmentType.Literal, "UPDATE ", null, SqlSegmentTag.UpdateKeyword),
                new(SqlSegmentType.Reference, table, null, SqlSegmentTag.UpdateTarget),
                new(SqlSegmentType.Literal, " "),
                new(SqlSegmentType.Raw, setFragment),
                new(SqlSegmentType.Literal, " WHERE ", null, SqlSegmentTag.WhereKeyword)
            };

            for (int i = 0; i < whereAssignments.Count; i++)
            {
                if (i > 0) segments.Add(new SqlSegment(SqlSegmentType.Literal, " AND "));
                segments.Add(new SqlSegment(SqlSegmentType.Raw, whereAssignments[i]));
            }

            var options = SqlInterpolOptions.GetOptions(dialect);
            var formatString = RenderSegmentsToFormatString(segments, dialect, options);

            var allExtractors = setColumns.Select(c => c.Extractor)
                                          .Concat(whereColumns.Select(c => c.Extractor))
                                          .ToList();
            var columnTypes = setColumns.Select(c => c.ClrType)
                                        .Concat(whereColumns.Select(c => c.ClrType))
                                        .ToArray();
            return new SqlBatchTemplate(formatString, item =>
            {
                var vals = new object?[allExtractors.Count];
                for (int i = 0; i < allExtractors.Count; i++) vals[i] = allExtractors[i](item!);
                return vals;
            }, columnTypes);
        });
    }

    public static ISqlTemplate GetDeleteTemplate<TEntity, TDto>(ISqlDialect dialect, string[] keyProperties)
    {
        Type dtoType = UnwrapType(typeof(TDto));
        var cacheKey = (typeof(TEntity), dtoType, dialect.GetType(), GetDialectCacheKey(dialect), string.Join("|", keyProperties));

        return _deleteCache.GetOrAdd(cacheKey, _ =>
        {
            var meta = SqlMetadataRegistry.GetMetadata<TEntity>();
            var props = SqlMetadataRegistry.GetDtoProperties(dtoType);
            var getters = SqlMetadataRegistry.GetArgumentGetters(dtoType);

            var table = new SqlTable<TEntity>(meta.Name, meta.Schema, alias: null);

            var whereColumns = new List<(SqlRawColumnReference ColRef, Func<object, object?> Extractor, Type ClrType)>();
            foreach (var keyName in keyProperties)
            {
                var prop = props.FirstOrDefault(p => p.Name.Equals(keyName, StringComparison.OrdinalIgnoreCase));
                if (prop == null) continue;
                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey == null) continue;
                whereColumns.Add((new SqlRawColumnReference(table.Reference, meta.Columns[matchingKey]), getters[prop.Name], prop.PropertyType));
            }

            if (whereColumns.Count == 0) throw new InvalidOperationException($"No key columns defined for DELETE on {typeof(TEntity).Name}.");

            var whereAssignments = whereColumns.Select(c => new SqlAssignmentFragment(c.ColRef, null, c.ClrType)).ToList();

            var segments = new List<SqlSegment>
            {
                new(SqlSegmentType.Literal, "DELETE FROM ", null, SqlSegmentTag.DeleteKeyword),
                new(SqlSegmentType.Reference, table),
                new(SqlSegmentType.Literal, " WHERE ", null, SqlSegmentTag.WhereKeyword)
            };

            for (int i = 0; i < whereAssignments.Count; i++)
            {
                if (i > 0) segments.Add(new SqlSegment(SqlSegmentType.Literal, " AND "));
                segments.Add(new SqlSegment(SqlSegmentType.Raw, whereAssignments[i]));
            }

            var options = SqlInterpolOptions.GetOptions(dialect);
            var formatString = RenderSegmentsToFormatString(segments, dialect, options);

            var extractors = whereColumns.Select(c => c.Extractor).ToList();
            var columnTypes = whereColumns.Select(c => c.ClrType).ToArray();
            return new SqlBatchTemplate(formatString, item =>
            {
                var vals = new object?[extractors.Count];
                for (int i = 0; i < extractors.Count; i++) vals[i] = extractors[i](item!);
                return vals;
            }, columnTypes);
        });
    }

    public static ISqlTemplate GetUpsertTemplate<TEntity, TDto>(ISqlDialect dialect, string[] keyProperties)
    {
        Type dtoType = UnwrapType(typeof(TDto));
        var cacheKey = (typeof(TEntity), dtoType, dialect.GetType(), GetDialectCacheKey(dialect), string.Join("|", keyProperties.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)));

        return _upsertCache.GetOrAdd(cacheKey, _ =>
        {
            if (!dialect.SupportedFeatures.Contains(SqlFeature.OnConflict))
                throw new SqlDialectException(dialect.Kind.ToString(), "UPSERT");

            var meta = SqlMetadataRegistry.GetMetadata<TEntity>();
            var props = SqlMetadataRegistry.GetDtoProperties(dtoType);
            var getters = SqlMetadataRegistry.GetArgumentGetters(dtoType);
            var keySet = new HashSet<string>(keyProperties, StringComparer.OrdinalIgnoreCase);

            var table = new SqlTable<TEntity>(meta.Name, meta.Schema, alias: null);

            var columns = new List<(SqlRawColumnReference ColRef, string PropertyName, Func<object, object?> Extractor, Type ClrType)>();
            foreach (var prop in props.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
            {
                var matchingKey = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase));
                if (matchingKey is null) continue;

                var colRef = new SqlRawColumnReference(table.Reference, meta.Columns[matchingKey]);
                columns.Add((colRef, prop.Name, getters[prop.Name], prop.PropertyType));
            }

            var insertAssignments = columns
                .Select(c => (ISqlAssignmentFragment)new SqlAssignmentFragment(c.ColRef, null, c.ClrType))
                .ToList();

            var updateAssignments = columns
                .Where(c => !keySet.Contains(c.PropertyName))
                .Select(c => (ISqlAssignmentFragment)new SqlAssignmentFragment(c.ColRef, null, c.ClrType))
                .ToList();

            var keyColumnRefs = columns
                .Where(c => keySet.Contains(c.PropertyName))
                .Select(c => (ISqlReference)c.ColRef)
                .ToList();

            if (updateAssignments.Count == 0)
                throw new InvalidOperationException($"UPSERT for {typeof(TEntity).Name} requires at least one non-key column to update.");

            if (keyColumnRefs.Count == 0)
                throw new InvalidOperationException($"No key columns resolved for UPSERT on {typeof(TEntity).Name}. Check the key selector.");

            var insertFragment = new SqlInsertValuesFragment(insertAssignments);
            var setFragment = new SqlSetFragment(updateAssignments);

            var segments = new List<SqlSegment>
            {
                new(SqlSegmentType.Literal, "INSERT INTO ", null, SqlSegmentTag.InsertKeyword),
                new(SqlSegmentType.Reference, table, null, SqlSegmentTag.InsertTarget),
                new(SqlSegmentType.Literal, "\n"),
                new(SqlSegmentType.Raw, insertFragment),
                new(SqlSegmentType.Literal, "\nON CONFLICT (", null, SqlSegmentTag.OnConflictKeyword)
            };

            for (int ki = 0; ki < keyColumnRefs.Count; ki++)
            {
                if (ki > 0) segments.Add(new SqlSegment(SqlSegmentType.Literal, ", "));
                segments.Add(new SqlSegment(SqlSegmentType.Reference, keyColumnRefs[ki]));
            }

            segments.Add(new SqlSegment(SqlSegmentType.Literal, ")\nDO UPDATE "));
            segments.Add(new SqlSegment(SqlSegmentType.Raw, setFragment));

            var options = SqlInterpolOptions.GetOptions(dialect);
            string formatString = RenderSegmentsToFormatString(segments, dialect, options);

            var insertExtractors = columns.Select(c => c.Extractor).ToList();
            var updateExtractors = columns.Where(c => !keySet.Contains(c.PropertyName)).Select(c => c.Extractor).ToList();
            var allExtractors = insertExtractors.Concat(updateExtractors).ToList();

            var columnTypes = columns.Select(c => c.ClrType)
                .Concat(columns.Where(c => !keySet.Contains(c.PropertyName)).Select(c => c.ClrType))
                .ToArray();

            return new SqlBatchTemplate(formatString, item =>
            {
                var vals = new object?[allExtractors.Count];
                for (int i = 0; i < allExtractors.Count; i++) vals[i] = allExtractors[i](item!);
                return vals;
            }, columnTypes);
        });
    }

    private static string RenderSegmentsToFormatString(
        List<SqlSegment> segments,
        ISqlDialect dialect,
        SqlInterpolOptions options)
    {
        var templateContext = new SqlTemplateContext(dialect, options);
        var preprocessor = options.Preprocessor ?? SqlSegmentPreprocessor.Instance;
        var pipeline = new SqlPipeline(preprocessor, options.EffectiveRewriters);
        var compiledSegments = pipeline.Process(segments, templateContext);

        var renderer = options.Renderer ?? SqlSegmentRenderer.Instance;
        var sb = new StringBuilder();
        for (int i = 0; i < compiledSegments.Count; i++)
            sb.Append(renderer.Render(templateContext, compiledSegments[i], i, compiledSegments) ?? string.Empty);

        return sb.ToString();
    }
}

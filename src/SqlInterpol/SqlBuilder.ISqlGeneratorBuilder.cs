using SqlInterpol.Configuration;
using SqlInterpol.Infrastructure;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol;

public partial class SqlBuilder : ISqlGeneratorBuilder
{
    /// <inheritdoc />
    ISqlContext ISqlGeneratorBuilder.Context => Context;

    /// <inheritdoc />
    bool ISqlGeneratorBuilder.HasDeferredParameters => _hasDeferredParameters;

    /// <inheritdoc />
    void ISqlGeneratorBuilder.MarkRequiresPipeline()
    {
        _requiresPipeline = true;
        FlushFastChunksToSegments();
    }

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendLiteral(string literal) =>
        AppendFastChunk(SqlSegmentType.Literal, literal);

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendParameterPlaceholder(string placeholder) =>
        AppendFastChunk(SqlSegmentType.Parameter, placeholder);

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendRaw(string rawSql, params string[]? segmentTags)
    {
        if (segmentTags is null or { Length: 0 })
        {
            AppendFastChunk(SqlSegmentType.Raw, rawSql);
            return;
        }

        _requiresPipeline = true;
        FlushFastChunksToSegments();
        (_segments ??= []).Add(new SqlSegment(SqlSegmentType.Raw, rawSql, renderMode: null, tags: segmentTags));
    }

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendSegment(SqlSegment segment)
    {
        FlushFastChunksToSegments();
        var segs = _segments ??= [];

        if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlSegmentCollectionFragment collection)
        {
            _requiresPipeline = true; // collection fragment
            string indent = string.Empty;
            if (segs.Count > 0)
            {
                var prev = segs[^1];
                if (prev.Type == SqlSegmentType.Literal || prev.Type == SqlSegmentType.Raw)
                    indent = SqlIndentationHelper.ExtractTrailingLineIndent(prev.Value?.ToString());
            }

            foreach (var innerSeg in collection.Segments)
            {
                if (SegmentDefersParameters(innerSeg))
                    _hasDeferredParameters = true;

                if (indent.Length > 0
                    && (innerSeg.Type == SqlSegmentType.Literal || innerSeg.Type == SqlSegmentType.Raw)
                    && innerSeg.Value is string s && s.Contains('\n'))
                {
                    segs.Add(new SqlSegment(innerSeg.Type, SqlIndentationHelper.ApplyIndent(s, indent), innerSeg.RenderMode, innerSeg.Tags));
                }
                else
                {
                    segs.Add(innerSeg);
                }
            }
        }
        else
        {
            if (SegmentDefersParameters(segment))
                _hasDeferredParameters = true;

            if (!IsFastPathSegment(segment))
                _requiresPipeline = true;

            segs.Add(segment);
        }
    }

    /// <inheritdoc />
    ISqlEntityBase? ISqlGeneratorBuilder.TryGetScopedEntity(string variableName)
    {
        if (TryGetScopedVariable(variableName, out var entity))
        {
            if (entity is ISqlDeclaration decl) return decl.Entity;
            return entity;
        }
        return null;
    }

    /// <inheritdoc />
    ISqlEntityBase? ISqlGeneratorBuilder.ResolveEntity(string variableName, bool wasAutoAliased, bool isDmlQuery, out string resolvedAlias)
    {
        if (TryGetScopedVariable(variableName, out var entity))
        {
            ISqlEntityBase? eBase = entity is ISqlDeclaration decl ? decl.Entity : entity;
            if (eBase is not null)
            {
                if (isDmlQuery && wasAutoAliased)
                {
                    resolvedAlias = string.Empty;
                }
                else
                {
                    string? alias = eBase.Reference.Alias;
                    if (!string.IsNullOrEmpty(alias))
                        resolvedAlias = alias;
                    else if (wasAutoAliased && (Context.Options.EntityAutoAliasing ?? false))
                        resolvedAlias = variableName;
                    else
                        resolvedAlias = string.Empty;
                }
                return eBase;
            }
        }

        resolvedAlias = string.Empty;
        return null;
    }

    /// <inheritdoc />
    string ISqlGeneratorBuilder.ResolveAlias(string variableName, string defaultTableName, bool wasAutoAliased)
    {
        if (TryGetScopedVariable(variableName, out var entity))
        {
            ISqlEntityBase? eBase = entity as ISqlEntityBase;
            if (entity is ISqlDeclaration decl) eBase = decl.Entity;

            if (eBase != null)
            {
                string? alias = eBase.Reference.Alias;
                if (!string.IsNullOrEmpty(alias)) return alias;
                
                if (wasAutoAliased && Context.Options.Value.EntityAutoAliasing)
                {
                    return variableName;
                }
            }
        }
        return "";
    }

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendDeclaration(string tableName, string? schema, string variableName, bool wasAutoAliased)
    {
        var genDb = (ISqlGeneratorBuilder)this;
        var dialect = genDb.Context.Dialect;
        genDb.AppendRaw(dialect.QuoteEntityName(tableName, !string.IsNullOrEmpty(schema) ? schema : null));

        string alias = genDb.ResolveAlias(variableName, tableName, wasAutoAliased);
        
        if (!string.IsNullOrEmpty(alias) && alias != tableName)
        {
            genDb.AppendRaw(" AS ", SqlSegmentTag.TableAliasAsKeyword);
            genDb.AppendRaw(dialect.QuoteIdentifier(alias));
        }
    }

    /// <inheritdoc />
    string ISqlGeneratorBuilder.ResolveFallbackAlias(string variableName)
    {
        if (TryGetScopedVariable(variableName, out var entity))
        {
            ISqlEntityBase? eBase = entity as ISqlEntityBase;
            if (entity is ISqlDeclaration decl) eBase = decl.Entity;
            if (eBase != null) return eBase.Reference.FallbackAlias ?? "";
        }
        return "";
    }
}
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
    void ISqlGeneratorBuilder.AppendRaw(string rawSql, params string[]? segmentTags)
    {
        _segments.Add(new SqlSegment(SqlSegmentType.Raw, rawSql, renderMode: null, tags: segmentTags));
    }

    /// <inheritdoc />
    void ISqlGeneratorBuilder.AppendSegment(SqlSegment segment)
    {
        if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlSegmentCollectionFragment collection)
        {
            string indent = string.Empty;
            if (_segments.Count > 0)
            {
                var prev = _segments[^1];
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
                    _segments.Add(new SqlSegment(innerSeg.Type, SqlIndentationHelper.ApplyIndent(s, indent), innerSeg.RenderMode, innerSeg.Tags));
                }
                else
                {
                    _segments.Add(innerSeg);
                }
            }
        }
        else
        {
            if (SegmentDefersParameters(segment))
                _hasDeferredParameters = true;

            _segments.Add(segment);
        }
    }

    /// <inheritdoc />
    string ISqlGeneratorBuilder.ResolveAlias(string variableName, string defaultTableName, bool wasAutoAliased)
    {
        if (ScopedVariables.TryGetValue(variableName, out var entity))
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
        if (ScopedVariables.TryGetValue(variableName, out var entity))
        {
            ISqlEntityBase? eBase = entity as ISqlEntityBase;
            if (entity is ISqlDeclaration decl) eBase = decl.Entity;
            if (eBase != null) return eBase.Reference.FallbackAlias ?? "";
        }
        return "";
    }
}
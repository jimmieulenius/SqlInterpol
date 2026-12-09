using System.ComponentModel;
using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Infrastructure;

/// <summary>
/// The internal engine interface used by both the runtime pipeline and the AOT Source Generator 
/// to construct SQL queries. 
/// 
/// Note: These methods are intentionally hidden from the public SqlBuilder API via 
/// explicit interface implementation to prevent IntelliSense pollution for end-users.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface ISqlGeneratorBuilder
{
    /// <summary>
    /// Gets the configuration and dialect context for the current builder.
    /// </summary>
    ISqlContext Context { get; }

    /// <summary>
    /// Indicates whether at least one Append call was successfully intercepted by the AOT source generator.
    /// </summary>
    bool IsAotIntercepted { get; set; }

    /// <summary>
    /// Indicates whether any previously appended segment defers parameter registration until <see cref="SqlBuilder.Build"/>
    /// (e.g. collection expansion, DTO expansion, subqueries, or JIT-fallback segments).
    /// When <see langword="true"/>, subsequent AOT-intercepted holes defer parameter registration to preserve exact left-to-right ordering.
    /// </summary>
    bool HasDeferredParameters { get; }

    /// <summary>
    /// Marks the current query as requiring full preprocessor and rewriter execution
    /// (e.g. when the AOT analyzer detects cross-dialect transpilation keywords or DML constructs).
    /// </summary>
    void MarkRequiresPipeline();

    /// <summary>
    /// Appends a SQL literal directly to the fast-path chunk buffer without allocating a <see cref="SqlSegment"/>.
    /// Automatically spills to <see cref="SqlSegment"/> instances if the query later enters the full pipeline.
    /// </summary>
    void AppendLiteral(string literal);

    /// <summary>
    /// Appends an already-registered parameter placeholder (e.g. <c>@p0</c>) directly to the fast-path chunk buffer
    /// without allocating a <see cref="SqlSegment"/>.
    /// </summary>
    void AppendParameterPlaceholder(string placeholder);

    /// <summary>
    /// Appends a raw string directly to the SQL stream.
    /// </summary>
    /// <param name="rawSql">The literal string to append.</param>
    /// <param name="segmentTags">Optional semantic tags (e.g., <see cref="SqlSegmentTag.WhereKeyword"/>) 
    /// used to synchronize the runtime state tracker during JIT fallback scenarios.</param>
    void AppendRaw(string rawSql, params string[]? segmentTags);

    /// <summary>
    /// Appends a fully materialized segment (usually a parameter or a deferred fragment) to the stream.
    /// </summary>
    void AppendSegment(SqlSegment segment);

    /// <summary>
    /// Resolves the correct alias or physical table name for a tracked entity variable at runtime in O(1) time.
    /// Respects the <see cref="SqlInterpolOptions.EntityAutoAliasing"/> toggle.
    /// </summary>
    /// <param name="variableName">The C# local variable name (e.g., "ol").</param>
    /// <param name="defaultTableName">The physical table name mapped via Roslyn at compile-time.</param>
    /// <param name="wasAutoAliased">True if the alias was derived via CallerArgumentExpression; False if explicitly provided.</param>
    /// <returns>The resolved string to use in the SQL query.</returns>
    string ResolveAlias(string variableName, string defaultTableName, bool wasAutoAliased);

    /// <summary>
    /// Emits a full table declaration for the FROM or JOIN clause (e.g., <c>[dbo].[Products] AS [p]</c>).
    /// Respects the <see cref="SqlInterpolOptions.EntityAutoAliasing"/> toggle.
    /// </summary>
    /// <param name="tableName">The physical table name mapped via Roslyn at compile-time.</param>
    /// <param name="schema">The optional schema mapped via Roslyn at compile-time.</param>
    /// <param name="variableName">The C# local variable name.</param>
    /// <param name="wasAutoAliased">True if the alias was derived via CallerArgumentExpression.</param>
    void AppendDeclaration(string tableName, string? schema, string variableName, bool wasAutoAliased);

    /// <summary>
    /// Returns the <c>FallbackAlias</c> for a tracked entity variable (e.g. the CLR type name),
    /// without considering the explicit alias or auto-aliasing rules.
    /// Used by the AOT emitter as a final prefix fallback when no explicit alias has been set yet.
    /// </summary>
    /// <param name="variableName">The C# local variable name (e.g., <c>"p"</c>).</param>
    /// <returns>The fallback alias string, or an empty string if not resolvable.</returns>
    string ResolveFallbackAlias(string variableName);

    /// <summary>
    /// Retrieves the scoped entity registered under <paramref name="variableName"/> without allocating segments.
    /// </summary>
    SqlInterpol.Schema.ISqlEntityBase? TryGetScopedEntity(string variableName) => null;

    /// <summary>
    /// Resolves both the scoped entity and its effective SQL alias in a single lookup.
    /// </summary>
    SqlInterpol.Schema.ISqlEntityBase? ResolveEntity(string variableName, bool wasAutoAliased, bool isDmlQuery, out string resolvedAlias)
    {
        resolvedAlias = isDmlQuery && wasAutoAliased ? string.Empty : ResolveAlias(variableName, string.Empty, wasAutoAliased);
        return TryGetScopedEntity(variableName);
    }
}

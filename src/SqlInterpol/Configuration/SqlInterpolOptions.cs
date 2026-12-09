using System.Runtime.CompilerServices;
using SqlInterpol.Dialects;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;

namespace SqlInterpol.Configuration;

/// <summary>
/// Configuration options for a <see cref="SqlBuilder"/> instance, controlling parameter naming,
/// collection rendering, enum formatting, and extensibility.
/// </summary>
/// <remarks>
/// Options are immutable for most properties (<c>init</c>-only). Use <c>with</c> expressions to
/// create modified copies. Pass an instance to a <see cref="SqlBuilder"/> constructor or set
/// defaults via <see cref="ISqlDialect.GetDefaultOptions"/>.
/// </remarks>
public record SqlInterpolOptions
{
    private sealed record CachedDialectBaseline(int GlobalExtensionCount, object? LastExtension, SqlInterpolOptions Baseline);

    private static readonly ConditionalWeakTable<ISqlDialect, CachedDialectBaseline> _dialectBaselineCache = new();
    private static readonly IReadOnlyList<ISqlPreprocessorRule> _emptyRules = [];

    private SqlMetadataBuilder? _metadata;
    private List<ISqlPreprocessorRule>? _preprocessorRules;
    private Dictionary<string, string[]>? _keywordTags;
    private List<ISqlMapping>? _mappings;
    private SqlSegmentRewriterCollection? _rewriters;
    private SqlSegmentRewriterCollection? _sharedRewriters;

    internal bool IsBoundToBuilder { get; set; }

    /// <summary>
    /// A factory method used to generate the default options for every newly created SqlBuilder.
    /// Configure this once at application startup.
    /// Example: SqlInterpolOptions.DefaultFactory = () => new SqlInterpolOptions { CrossDialectSqlTranspilation = false };
    /// </summary>
    public static Func<SqlInterpolOptions>? DefaultFactory { get; set; }

    /// <summary>
    /// Gets the starting index used when generating parameter names (e.g. <c>0</c> → <c>@p0</c>, <c>1</c> → <c>@p1</c>).
    /// When <see langword="null"/>, the active dialect's default starting index is used.
    /// </summary>
    public int? ParameterIndexStart { get; init; }

    /// <summary>
    /// Gets an override for the dialect's default parameter prefix (e.g. <c>"@"</c>, <c>":"</c>).
    /// When <see langword="null"/>, the active dialect's <see cref="ISqlDialect.ParameterPrefix"/> is used.
    /// </summary>
    public string? ParameterPrefixOverride { get; init; }

    /// <summary>
    /// Gets or sets the separator inserted between collection elements.
    /// When <see langword="null"/>, defaults to <c>", "</c>.
    /// </summary>
    public string? CollectionSeparator { get; set; }

    /// <summary>
    /// Gets or sets how collection values are laid out in the SQL output.
    /// When <see langword="null"/>, defaults to <see cref="SqlCollectionLayout.Horizontal"/>.
    /// </summary>
    public SqlCollectionLayout? CollectionLayout { get; set; }

    /// <summary>
    /// Gets or sets the number of spaces used for vertical collection indentation.
    /// When <see langword="null"/>, defaults to <c>4</c>.
    /// </summary>
    public int? IndentSize { get; set; }

    /// <summary>
    /// Gets or sets how enum values are rendered in SQL output.
    /// When <see langword="null"/>, defaults to <see cref="SqlEnumFormat.Integer"/>.
    /// </summary>
    public SqlEnumFormat? EnumFormat { get; set; }

    /// <summary>
    /// Gets or sets a global override for the maximum number of parameters allowed per query.
    /// If left null, the engine defaults to the dialect's native maximum limit.
    /// </summary>
    public int? QueryParametersMaxCount { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether [CallerArgumentExpression] variable names 
    /// (e.g., `out var p`) should automatically be applied as SQL aliases for the generated entities.
    /// When <see langword="null"/>, defaults to <see langword="false"/> to ensure backward compatibility.
    /// </summary>
    public bool? EntityAutoAliasing { get; set; }

    /// <summary>
    /// When true, the engine will structurally transpile known Meta-SQL keywords 
    /// (like LIMIT / OFFSET) into the syntax required by the active database dialect.
    /// When <see langword="null"/>, defaults to <see langword="true"/>.
    /// </summary>
    public bool? CrossDialectSqlTranspilation { get; set; }

    /// <summary>
    /// Gets the active dialect kind. Set automatically by <see cref="SqlBuilder"/> when constructing the context.
    /// </summary>
    public SqlDialectKind Dialect { get; init; } = SqlDialectKind.Ansi;

    /// <summary>
    /// Gets an optional custom <see cref="ISqlSegmentPreprocessor"/>.
    /// When <see langword="null"/>, <c>SqlSegmentPreprocessor.Instance</c> is used.
    /// </summary>
    public ISqlSegmentPreprocessor? Preprocessor { get; init; }

    /// <summary>
    /// A pipeline of custom lexical rules executed before the core preprocessor.
    /// Modify this list to inject advanced syntax recognition from extension packages.
    /// </summary>
    public List<ISqlPreprocessorRule> PreprocessorRules => _preprocessorRules ??= [];

    internal bool HasPreprocessorRules => _preprocessorRules is { Count: > 0 };

    internal IReadOnlyList<ISqlPreprocessorRule> EffectivePreprocessorRules =>
        _preprocessorRules ?? _emptyRules;

    /// <summary>
    /// The compilation pipeline modules. Modifying this list allows you to inject 
    /// custom SQL structural transformations. Duplicate rewriter types are safely ignored.
    /// </summary>
    public SqlSegmentRewriterCollection Rewriters
    {
        get
        {
            if (_rewriters is not null)
                return _rewriters;

            var cloned = new SqlSegmentRewriterCollection();
            if (_sharedRewriters is not null)
            {
                for (int i = 0; i < _sharedRewriters.Count; i++)
                    cloned.Add(_sharedRewriters[i]);
            }

            _rewriters = cloned;
            return cloned;
        }
    }

    internal SqlSegmentRewriterCollection EffectiveRewriters =>
        _rewriters ?? _sharedRewriters ?? Rewriters;

    /// <summary>
    /// Gets an optional custom <see cref="ISqlSegmentRenderer"/>.
    /// When <see langword="null"/>, <c>SqlSegmentRenderer.Instance</c> is used.
    /// </summary>
    public ISqlSegmentRenderer? Renderer { get; init; }

    /// <summary>
    /// Gets the fluent builder for configuring database schema metadata.
    /// </summary>
    public SqlMetadataBuilder Metadata
    {
        get
        {
            if (_metadata is null)
            {
                _metadata = new SqlMetadataBuilder(this);
                if (IsBoundToBuilder && !ReferenceEquals(SqlMetadataRegistry.ActiveOptions.Value, this))
                    SqlMetadataRegistry.ActiveOptions.Value = this;
            }
            return _metadata;
        }
    }

    /// <summary>
    /// A registry of custom keywords and their associated lexical tags.
    /// Extension packages can add keywords here so the Lexer automatically identifies them!
    /// </summary>
    public Dictionary<string, string[]> KeywordTags =>
        _keywordTags ??= new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

    internal bool HasKeywordTags => _keywordTags is { Count: > 0 };

    /// <summary>
    /// An optional hook to capture query build metrics. 
    /// If null, telemetry allocation and timing are completely bypassed.
    /// </summary>
    public Action<SqlQueryTelemetry>? OnQueryBuilt { get; set; }
    
    /// <summary>
    /// Provides a resolved, strictly non-nullable view of the configuration options.
    /// </summary>
    public SqlInterpolOptionsValue Value => new SqlInterpolOptionsValue(this);

    public List<ISqlMapping> Mappings
    {
        get
        {
            if (_mappings is null)
            {
                _mappings = [];
                if (IsBoundToBuilder && !ReferenceEquals(SqlMetadataRegistry.ActiveOptions.Value, this))
                    SqlMetadataRegistry.ActiveOptions.Value = this;
            }
            return _mappings;
        }
    }

    internal bool HasMappings => _mappings is { Count: > 0 };

    internal bool HasMetadataOrMappings => _metadata is not null || _mappings is { Count: > 0 };

    /// <summary>
    /// Creates a new instance of options and automatically applies any globally registered extensions.
    /// </summary>
    public SqlInterpolOptions()
    {
        _rewriters =
        [
            new SqlCoreSyntaxRewriter(),
            new SqlSelectIntoRewriter(),
            new SqlMultiTableDmlRewriter(),
            new SqlProcedureCallRewriter()
        ];

        // Pull the deduplicated list of extensions from the registry!
        var globals = SqlExtensionRegistry.GetGlobalExtensions();
        for (int i = 0; i < globals.Count; i++)
        {
            globals[i].Register(this);
        }
    }

    /// <summary>
    /// Lightweight internal shell constructor that shares a cached per-dialect baseline
    /// without re-allocating default rewriters or empty extension collections.
    /// </summary>
    private SqlInterpolOptions(SqlInterpolOptions baseline, SqlDialectKind dialectKind)
    {
        ParameterIndexStart = baseline.ParameterIndexStart;
        ParameterPrefixOverride = baseline.ParameterPrefixOverride;
        CollectionSeparator = baseline.CollectionSeparator;
        CollectionLayout = baseline.CollectionLayout;
        IndentSize = baseline.IndentSize;
        EnumFormat = baseline.EnumFormat;
        QueryParametersMaxCount = baseline.QueryParametersMaxCount;
        EntityAutoAliasing = baseline.EntityAutoAliasing;
        CrossDialectSqlTranspilation = baseline.CrossDialectSqlTranspilation;
        Dialect = dialectKind;
        Preprocessor = baseline.Preprocessor;
        Renderer = baseline.Renderer;
        OnQueryBuilt = baseline.OnQueryBuilt;

        _sharedRewriters = baseline._rewriters ?? baseline._sharedRewriters;

        if (baseline._preprocessorRules is { Count: > 0 })
            _preprocessorRules = [.. baseline._preprocessorRules];

        if (baseline._keywordTags is { Count: > 0 })
            _keywordTags = new Dictionary<string, string[]>(baseline._keywordTags, StringComparer.OrdinalIgnoreCase);

        if (baseline._mappings is { Count: > 0 })
            _mappings = [.. baseline._mappings];
    }

    /// <summary>
    /// Copy constructor used by <c>with</c> expressions. Deep-copies mutable collections
    /// so dialect defaults and caller-supplied overrides never leak mutations across builders.
    /// </summary>
    protected SqlInterpolOptions(SqlInterpolOptions original)
    {
        ParameterIndexStart = original.ParameterIndexStart;
        ParameterPrefixOverride = original.ParameterPrefixOverride;
        CollectionSeparator = original.CollectionSeparator;
        CollectionLayout = original.CollectionLayout;
        IndentSize = original.IndentSize;
        EnumFormat = original.EnumFormat;
        QueryParametersMaxCount = original.QueryParametersMaxCount;
        EntityAutoAliasing = original.EntityAutoAliasing;
        CrossDialectSqlTranspilation = original.CrossDialectSqlTranspilation;
        Dialect = original.Dialect;
        Preprocessor = original.Preprocessor;
        Renderer = original.Renderer;
        OnQueryBuilt = original.OnQueryBuilt;

        if (original._preprocessorRules is { Count: > 0 })
            _preprocessorRules = [.. original._preprocessorRules];

        if (original._keywordTags is { Count: > 0 })
            _keywordTags = new Dictionary<string, string[]>(original._keywordTags, StringComparer.OrdinalIgnoreCase);

        if (original._mappings is { Count: > 0 })
            _mappings = [.. original._mappings];

        var sourceRewriters = original._rewriters ?? original._sharedRewriters;
        if (sourceRewriters is not null)
        {
            var clonedRewriters = new SqlSegmentRewriterCollection();
            for (int i = 0; i < sourceRewriters.Count; i++)
                clonedRewriters.Add(sourceRewriters[i]);
            _rewriters = clonedRewriters;
        }
    }

    private static SqlInterpolOptions GetOrCreateDialectBaseline(ISqlDialect dialect)
    {
        var globals = SqlExtensionRegistry.GetGlobalExtensions();
        int globalCount = globals.Count;
        object? lastExt = globalCount > 0 ? globals[globalCount - 1] : null;

        if (_dialectBaselineCache.TryGetValue(dialect, out var cached) &&
            cached.GlobalExtensionCount == globalCount &&
            ReferenceEquals(cached.LastExtension, lastExt))
        {
            return cached.Baseline;
        }

        var baseline = dialect.GetDefaultOptions() with { Dialect = dialect.Kind };
        _dialectBaselineCache.AddOrUpdate(dialect, new CachedDialectBaseline(globalCount, lastExt, baseline));
        return baseline;
    }

    /// <summary>
    /// Resolves the final options by coalescing the user's explicit overrides safely on top of the dialect's baseline defaults.
    /// </summary>
    /// <param name="dialect">The dialect whose defaults provide the baseline.</param>
    /// <param name="overrides">The optional user-provided overrides.</param>
    /// <returns>A new <see cref="SqlInterpolOptions"/> combining the dialect's defaults and user overrides.</returns>
    public static SqlInterpolOptions GetOptions(ISqlDialect dialect, SqlInterpolOptions? overrides = null)
    {
        if (overrides == null)
        {
            if (DefaultFactory is null)
            {
                var baseline = GetOrCreateDialectBaseline(dialect);
                return new SqlInterpolOptions(baseline, dialect.Kind);
            }

            return dialect.GetDefaultOptions() with { Dialect = dialect.Kind };
        }

        var defaultOptions = DefaultFactory is null
            ? GetOrCreateDialectBaseline(dialect)
            : dialect.GetDefaultOptions();

        // Coalesce the user's explicit overrides safely on top of the defaults.
        // The custom copy constructor clones Rewriters/Rules/Mappings so `overrides` is never mutated.
        var merged = overrides with
        {
            Dialect = dialect.Kind,
            ParameterIndexStart = overrides.ParameterIndexStart ?? defaultOptions.ParameterIndexStart,
            ParameterPrefixOverride = overrides.ParameterPrefixOverride ?? defaultOptions.ParameterPrefixOverride,
            CollectionSeparator = overrides.CollectionSeparator ?? defaultOptions.CollectionSeparator,
            CollectionLayout = overrides.CollectionLayout ?? defaultOptions.CollectionLayout,
            IndentSize = overrides.IndentSize ?? defaultOptions.IndentSize,
            EnumFormat = overrides.EnumFormat ?? defaultOptions.EnumFormat,
            QueryParametersMaxCount = overrides.QueryParametersMaxCount ?? defaultOptions.QueryParametersMaxCount,
            EntityAutoAliasing = overrides.EntityAutoAliasing ?? defaultOptions.EntityAutoAliasing,
            CrossDialectSqlTranspilation = overrides.CrossDialectSqlTranspilation ?? defaultOptions.CrossDialectSqlTranspilation,
            Preprocessor = overrides.Preprocessor ?? defaultOptions.Preprocessor,
            Renderer = overrides.Renderer ?? defaultOptions.Renderer,
            OnQueryBuilt = overrides.OnQueryBuilt ?? defaultOptions.OnQueryBuilt
        };

        // Merge dialect-specific rewriters into the cloned collection (deduplicated by type).
        var defaultRewriters = defaultOptions._rewriters ?? defaultOptions._sharedRewriters;
        if (defaultRewriters is not null)
        {
            for (int i = 0; i < defaultRewriters.Count; i++)
                merged.Rewriters.Add(defaultRewriters[i]);
        }

        return merged;
    }
}

/// <summary>
/// A lightweight wrapper providing non-nullable access to SQL options, returning safe 
/// defaults to satisfy the type system. (Note: Inside the engine, dialect defaults are 
/// already merged by GetOptions() before accessing this, so these defaults are purely fallback guarantees).
/// </summary>
public readonly struct SqlInterpolOptionsValue(SqlInterpolOptions opt)
{
    public int ParameterIndexStart => opt.ParameterIndexStart ?? 0;
    public string? ParameterPrefixOverride => opt.ParameterPrefixOverride;
    public string CollectionSeparator => opt.CollectionSeparator ?? ", ";
    public SqlCollectionLayout CollectionLayout => opt.CollectionLayout ?? SqlCollectionLayout.Horizontal;
    public int IndentSize => opt.IndentSize ?? 4;
    public SqlEnumFormat EnumFormat => opt.EnumFormat ?? SqlEnumFormat.Integer;
    public int QueryParametersMaxCount => opt.QueryParametersMaxCount ?? 999;
    public bool EntityAutoAliasing => opt.EntityAutoAliasing ?? false;
    public bool CrossDialectSqlTranspilation => opt.CrossDialectSqlTranspilation ?? true;
}

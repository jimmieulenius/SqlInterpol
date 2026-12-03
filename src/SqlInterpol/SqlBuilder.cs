using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.Execution;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol;

/// <summary>
/// The primary entry point for building parameterized, dialect-aware SQL queries using C# interpolated strings.
/// </summary>
public partial class SqlBuilder : ISqlEntityRegistry
{
    private List<SqlSegment> _segments = [];
    private readonly List<ISqlEntityBase> _entities = [];
    private bool _hasDeferredParameters;

    private static readonly IReadOnlyDictionary<string, (SqlFeature Feature, string Name)> _tagFeatureMap =
        new Dictionary<string, (SqlFeature, string)>(StringComparer.OrdinalIgnoreCase)
        {
            [SqlSegmentTag.ForUpdateKeyword]  = (SqlFeature.ForUpdate,  "FOR UPDATE"),
            [SqlSegmentTag.ForShareKeyword]   = (SqlFeature.ForShare,   "FOR SHARE"),
            [SqlSegmentTag.ReturningKeyword]     = (SqlFeature.Returning,     "RETURNING"),
            [SqlSegmentTag.ReturningIntoKeyword] = (SqlFeature.ReturningInto, "RETURNING INTO"),
            [SqlSegmentTag.OnConflictKeyword] = (SqlFeature.OnConflict, "ON CONFLICT"),
            [SqlSegmentTag.DeleteAsKeyword]   = (SqlFeature.DeleteAs,   "DELETE with target alias"),
            [SqlSegmentTag.UpdateAsKeyword]   = (SqlFeature.UpdateAs,   "UPDATE with target alias"),
        };

    internal Dictionary<string, ISqlEntityBase> ScopedVariables { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the context holding the dialect, renderer, options, and parameters for this builder.
    /// </summary>
    public SqlContext Context { get; }
    
    /// <summary>
    /// Indicates whether at least one Append call was successfully intercepted by the AOT source generator.
    /// </summary>
    public bool IsAotIntercepted { get; set; } = false;

    /// <summary>
    /// Remembers the AOT interception status of the most recently built query. 
    /// Exposed publicly for testing frameworks and custom dialect authors.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public bool LastBuildWasAotIntercepted { get; private set; }
    
    private ISqlSegmentRenderer Renderer => Context.Options?.Renderer ?? SqlSegmentRenderer.Instance;
    
    internal IReadOnlyList<SqlSegment> Segments => _segments;
    
    /// <summary>
    /// Gets the current index of the segment being rendered within the timeline. 
    /// </summary>
    public int CurrentRenderIndex { get; internal set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlBuilder"/> class for the specified dialect.
    /// </summary>
    public SqlBuilder(ISqlDialect dialect, SqlInterpolOptions? options = null)
    {
        var finalOptions = SqlInterpolOptions.GetOptions(dialect, options);
        var renderer = finalOptions.Renderer ?? SqlSegmentRenderer.Instance;
        
        Context = new SqlContext(this, dialect, renderer, finalOptions);
        
        SqlMetadataRegistry.ActiveOptions.Value = finalOptions;
    }

    private SqlBuilder Append(string? value)
    {
        if (string.IsNullOrEmpty(value)) return this;
        
        _segments.Add(new SqlSegment(SqlSegmentType.Literal, value));

        return this;
    }

    /// <summary>
    /// Appends an interpolated SQL string to the current query being built.
    /// </summary>
    public SqlBuilder Append([InterpolatedStringHandlerArgument("")] ref SqlQueryInterpolatedStringHandler handler)
    {
        int beforeCount = _segments.Count;
        handler.TransferSegments(_segments);
        if (!_hasDeferredParameters)
        {
            for (int i = beforeCount; i < _segments.Count; i++)
            {
                if (SegmentDefersParameters(_segments[i]))
                {
                    _hasDeferredParameters = true;
                    break;
                }
            }
        }
        return this;
    }

    /// <summary>
    /// Appends a newline to the current query.
    /// </summary>
    public SqlBuilder AppendLine() => Append(Environment.NewLine);

    /// <summary>
    /// Appends an interpolated SQL string followed by a newline to the current query.
    /// </summary>
    public SqlBuilder AppendLine([InterpolatedStringHandlerArgument("")] ref SqlQueryInterpolatedStringHandler handler)
    {
        Append(ref handler);
        return AppendLine();
    }

    /// <summary>
    /// Clears all accumulated segments and resets the builder's internal parameter state, making it ready for a new query.
    /// </summary>
    public virtual SqlBuilder Clear()
    {
        _segments.Clear();
        Context.Reset();
        IsAotIntercepted = false;
        _hasDeferredParameters = false;
        return this;
    }

    /// <summary>
    /// Parses an inline interpolated SQL string into a frozen intermediate representation fragment.
    /// </summary>
    public ISqlFragment Fragment([InterpolatedStringHandlerArgument("")] ref SqlQueryInterpolatedStringHandler handler)
    {
        var segments = new List<SqlSegment>();
        handler.TransferSegments(segments);
        
        return new SqlSegmentCollectionFragment(segments);
    }

    /// <summary>
    /// Builds a frozen sequence fragment imperatively via a callback.
    /// </summary>
    public ISqlFragment Fragment(Action<SqlBuilder> buildAction)
    {
        var subBuilder = new SqlBuilder(Context.Dialect, Context.Options);
        
        foreach (var kvp in ScopedVariables)
        {
            subBuilder.ScopedVariables[kvp.Key] = kvp.Value;
        }

        buildAction(subBuilder);

        return new SqlSegmentCollectionFragment(subBuilder.Segments);
    }

    /// <summary>
    /// Compiles an interpolated SQL string into a reusable template.
    /// </summary>
    public ISqlTemplate Template([InterpolatedStringHandlerArgument("")] ref SqlQueryInterpolatedStringHandler handler)
    {
        var segments = new List<SqlSegment>();
        handler.TransferSegments(segments);

        var preprocessor = Context.Options.Preprocessor ?? SqlSegmentPreprocessor.Instance;
        var pipeline = new SqlPipeline(preprocessor, Context.Options.Rewriters);
        
        var compiledSegments = pipeline.Process(segments, Context);

        var vsb = new ValueStringBuilder(stackalloc char[2048]);
        try
        {
            var templateArgs = new List<SqlTemplateArgument>();
            int holeIndex = 0;

            for (int i = 0; i < compiledSegments.Count; i++)
            {
                var segment = compiledSegments[i];
                
                if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlArgumentFragment argFrag)
                {
                    vsb.Append($"{{{holeIndex++}}}");
                    templateArgs.Add(new SqlTemplateArgument(argFrag.Name));
                }
                else if (segment.Type == SqlSegmentType.Unresolved || segment.Type == SqlSegmentType.Parameter)
                {
                    vsb.Append($"{{{holeIndex++}}}");
                    templateArgs.Add(new SqlTemplateArgument(segment.Value));
                }
                else
                {
                    CurrentRenderIndex = i;
                    var rendered = Renderer.Render(Context, segment, i, compiledSegments);
                    if (rendered != null)
                    {
                        rendered = rendered.Replace("{", "{{").Replace("}", "}}");
                        vsb.Append(rendered);
                    }
                }
            }

#pragma warning disable SQLIA10 
            return new SqlTemplate(vsb.ToString(), templateArgs.ToArray());
#pragma warning restore SQLIA10
        }
        finally
        {
            vsb.Dispose();
        }
    }

    /// <summary>
    /// Compiles an interpolated SQL string into a reusable template, assigning it to the output parameter.
    /// </summary>
    public SqlBuilder Template(out ISqlTemplate template, [InterpolatedStringHandlerArgument("")] ref SqlQueryInterpolatedStringHandler handler)
    {
#pragma warning disable SQLIA07
        template = Template(ref handler);
#pragma warning restore SQLIA07
        return this;
    }

    /// <summary>
    /// Captures the SQL written by the action into an isolated buildable query scope.
    /// </summary>
    public ISqlQuery Query(Action action)
    {
        var mainSegments = _segments;
        var scopedSegments = new List<SqlSegment>();

        try
        {
            _segments = scopedSegments;
            action();
        }
        finally
        {
            _segments = mainSegments;
        }

        return new SqlQuery(scopedSegments);
    }

    /// <summary>
    /// Builds all accumulated segments into a result containing the rendered SQL string and typed parameters.
    /// </summary>
    public SqlQueryResult Build(
        object? arguments = null, 
        bool clear = true,
        [CallerMemberName] string callerMemberName = "",
        [CallerFilePath] string callerFilePath = "",
        [CallerLineNumber] int callerLineNumber = 0)
    {
        try
        {
            var options = Context.Options;

            if (options.OnQueryBuilt == null)
            {
                return BuildSegments(_segments, arguments);
            }

            var sw = Stopwatch.StartNew();
            var result = BuildSegments(_segments, arguments);
            sw.Stop();

            options.OnQueryBuilt.Invoke(new SqlQueryTelemetry(
                CallerMemberName: callerMemberName,
                FilePath: callerFilePath,
                LineNumber: callerLineNumber,
                WasAotIntercepted: IsAotIntercepted,
                ParameterCount: result.Parameters.Count,
                BuildDuration: sw.Elapsed
            ));

            return result;
        }
        finally
        {
            LastBuildWasAotIntercepted = IsAotIntercepted;
            
            if (clear)
            {
                Clear();
            }
        }
    }

    /// <summary>
    /// Builds a previously captured query into a result.
    /// </summary>
    public SqlQueryResult Build(
        ISqlQuery query, 
        object? arguments = null,
        [CallerMemberName] string callerMemberName = "",
        [CallerFilePath] string callerFilePath = "",
        [CallerLineNumber] int callerLineNumber = 0)
    {
        try
        {
            var options = Context.Options;

            if (options.OnQueryBuilt == null)
            {
                return BuildSegments(query.Segments, arguments);
            }

            var sw = Stopwatch.StartNew();
            var result = BuildSegments(query.Segments, arguments);
            sw.Stop();

            options.OnQueryBuilt.Invoke(new SqlQueryTelemetry(
                CallerMemberName: callerMemberName,
                FilePath: callerFilePath,
                LineNumber: callerLineNumber,
                WasAotIntercepted: IsAotIntercepted,
                ParameterCount: result.Parameters.Count,
                BuildDuration: sw.Elapsed
            ));

            return result;
        }
        finally
        {
            LastBuildWasAotIntercepted = IsAotIntercepted;
        }
    }

    private SqlQueryResult BuildSegments(IReadOnlyList<SqlSegment> segmentsToBuild, object? arguments)
    {
        var previousOptions = SqlMetadataRegistry.ActiveOptions.Value;
        SqlMetadataRegistry.ActiveOptions.Value = Context.Options;

        try
        {
            List<SqlSegment>? resolvedSegments = null;
            IReadOnlyDictionary<string, Func<object, object?>>? getters = null;

            if (arguments != null)
            {
                getters = SqlMetadataRegistry.GetArgumentGetters(arguments.GetType());
            }

            for (int i = 0; i < segmentsToBuild.Count; i++)
            {
                var segment = segmentsToBuild[i];
                
                if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlArgumentFragment argFragment)
                {
                    resolvedSegments ??= [.. segmentsToBuild];

                    string argName = argFragment.Name;
                    bool resolved = false;

                    if (getters != null && getters.TryGetValue(argName, out var getter))
                    {
                        object? val = getter(arguments!);
                        resolvedSegments[i] = new SqlSegment(SqlSegmentType.Unresolved, val)
                        {
                            ClrType = val?.GetType() ?? typeof(object)
                        };
                        resolved = true;
                    }

                    if (!resolved)
                    {
                        throw new ArgumentException(
                            $"The SQL template requires an argument named '{argName}', but it was not provided globally or locally.");
                    }
                }
            }

            var finalInputSegments = resolvedSegments != null ? (IReadOnlyList<SqlSegment>)resolvedSegments : segmentsToBuild;

            var preprocessor = Context.Options.Preprocessor ?? SqlSegmentPreprocessor.Instance;
            var pipeline = new SqlPipeline(preprocessor, Context.Options.Rewriters);
            
            var compiledSegments = pipeline.Process(finalInputSegments, Context);

            foreach (var segment in compiledSegments)
            {
                SqlFeature? requiredFeature = null;
                string? featureName = null;

                if (segment.Value is ISqlFeatureRequirement req)
                {
                    requiredFeature = req.RequiredFeature;
                    featureName = req.FeatureName;
                }
                else if (segment.Tags != null)
                {
                    for (int t = 0; t < segment.Tags.Length; t++)
                    {
                        if (_tagFeatureMap.TryGetValue(segment.Tags[t], out var mapped))
                        {
                            requiredFeature = mapped.Feature;
                            featureName = mapped.Name;
                            break;
                        }
                    }
                }

                if (requiredFeature.HasValue && !Context.Dialect.SupportedFeatures.Contains(requiredFeature.Value))
                {
                    throw new SqlDialectException(Context.Dialect.Kind.ToString(), featureName!);
                }
            }

            var vsb = new ValueStringBuilder(stackalloc char[2048]);

            try
            {
                for (int i = 0; i < compiledSegments.Count; i++)
                {
                    CurrentRenderIndex = i;
                    vsb.Append(Renderer.Render(Context, compiledSegments[i], i, compiledSegments) ?? string.Empty);
                }
                return new SqlQueryResult(vsb.ToString(), Context.GetParameters());
            }
            finally
            {
                vsb.Dispose();
            }
        }
        finally
        {
            SqlMetadataRegistry.ActiveOptions.Value = previousOptions;
        }
    }

    internal static bool SegmentDefersParameters(SqlSegment segment)
    {
        if (segment.Type == SqlSegmentType.Unresolved)
            return segment.Value is not ISqlEntityBase || segment.Value is ISqlQuery or ISqlQueryFragment;

        if (segment.Type == SqlSegmentType.Parameter)
            return segment.ClrType is not null;

        if (segment.Type == SqlSegmentType.Raw)
            return segment.Value is ISqlFragment;

        return segment.Value is ISqlQuery or ISqlQueryFragment;
    }

    internal void AppendSegment(SqlSegment segment)
    {
        if (SegmentDefersParameters(segment))
            _hasDeferredParameters = true;

        _segments.Add(segment);
    }

    internal SqlSegment ProcessValue(object? value)
    {
        if (value is SqlSegment segment) 
            return segment;

        if (value is ISqlEntityBase entity) 
            return new SqlSegment(SqlSegmentType.Unresolved, entity);

        if (value is ISqlFragment fragment) 
            return new SqlSegment(SqlSegmentType.Raw, fragment);

        return new SqlSegment(SqlSegmentType.Unresolved, value);
    }

    internal SqlSegment ProcessValue(object? value, Type clrType, SqlQueryParameterMetadata? metadata)
    {
        if (value is SqlSegment or ISqlFragment or ISqlEntityBase)
            return ProcessValue(value);

        if (metadata is null)
            return new SqlSegment(SqlSegmentType.Unresolved, value) { ClrType = clrType };

        return new SqlSegment(SqlSegmentType.Parameter, value) { ClrType = clrType, Metadata = metadata };
    }

    ISqlEntityBase<T> ISqlEntityRegistry.RegisterEntity<T>(string? name, string? schema, string? alias)
    {
        var entity = CreateEntity<T>(name, schema, alias);
        _entities.Add(entity);

        return entity;
    }

    internal ISqlEntityBase<T> CreateEntity<T>(string? name = null, string? schema = null, string? alias = null)
    {
        var meta = SqlMetadataRegistry.GetMetadata<T>(Context.Options);
        
        string physicalName = name ?? meta.Name;
        string? physicalSchema = schema ?? meta.Schema;

        if (meta.Type == SqlEntityType.View)
        {
            return new SqlView<T>(physicalName, physicalSchema, alias);
        }
        
        return new SqlTable<T>(physicalName, physicalSchema, alias);
    }
}

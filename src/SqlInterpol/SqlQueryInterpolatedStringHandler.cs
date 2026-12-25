using System.Buffers;
using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SqlInterpol.Configuration;
using SqlInterpol.Execution;
using SqlInterpol.Infrastructure;
using SqlInterpol.Pipeline;
using SqlInterpol.Schema;
using SqlInterpol.Segments;

namespace SqlInterpol;

/// <summary>
/// A high-performance, zero-allocation interpolated string handler that defers evaluation
/// of interpolation holes until the builder requests them, enabling both the AOT interceptor
/// path (which calls <see cref="GetSegment"/>) and the JIT fallback path
/// (which calls <see cref="TransferSegments"/>).
/// </summary>
[InterpolatedStringHandler]
public ref struct SqlQueryInterpolatedStringHandler
{
    private readonly SqlBuilder _builder;

    /// <summary>
    /// A deferred representation of a single literal or formatted hole in the interpolated string.
    /// Stored in a pooled array to avoid per-hole heap allocations.
    /// </summary>
    public struct PendingHole
    {
        /// <summary>Gets or sets a value indicating whether this slot holds a raw SQL literal.</summary>
        public bool IsLiteral;

        /// <summary>
        /// When <see cref="IsLiteral"/> is <see langword="true"/>, holds the literal text.
        /// When <see langword="false"/>, holds an optional format specifier (e.g., <c>"alias"</c>, <c>"decl"</c>).
        /// </summary>
        public string? StringValue;

        /// <summary>When <see cref="IsLiteral"/> is <see langword="false"/>, holds the interpolated value.</summary>
        public object? ObjectValue;

        /// <summary>
        /// The declared CLR type captured at <c>AppendFormatted&lt;T&gt;</c>, preserved even when
        /// <see cref="ObjectValue"/> is <see langword="null"/>.
        /// </summary>
        public Type? ClrType;

        /// <summary>
        /// Optional cold-path metadata sidecar populated for <see cref="SqlQueryInputParameter{T}"/>
        /// overrides and <see cref="SqlQueryOutputParameter{T}"/> handles.
        /// </summary>
        internal SqlQueryParameterMetadata? Metadata;

        /// <summary>
        /// The C# source expression captured via
        /// <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/>
        /// (e.g., <c>"p.Name"</c>), used for entity variable and property column resolution.
        /// </summary>
        public string? Expression;
    }

    private PendingHole[] _holes;
    private int _count;

    public SqlQueryInterpolatedStringHandler(int literalLength, int formattedCount, SqlBuilder builder, out bool shouldAppend)
    {
        _builder = builder;
        shouldAppend = true;
        int estimated = (literalLength / 10) + formattedCount + 2;
        _holes = ArrayPool<PendingHole>.Shared.Rent(Math.Max(estimated, 16));
        _count = 0;
    }

    public void AppendLiteral(string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        if (_count >= _holes.Length) GrowBuffer();
        _holes[_count++] = new PendingHole { IsLiteral = true, StringValue = value };
    }

    public void AppendFormatted<T>(T value, string? format = null, [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value is ISqlClaimableOutputParameter claimable)
        {
            claimable.ClaimForQueryHole();
            if (_count >= _holes.Length) GrowBuffer();
            _holes[_count++] = new PendingHole
            {
                IsLiteral = false,
                ObjectValue = claimable.InitialInputValue,
                ClrType = claimable.ValueClrType,
                Metadata = new SqlQueryParameterMetadata
                {
                    Direction = claimable.Direction,
                    DbType = claimable.DbType,
                    Size = claimable.Size,
                    Precision = claimable.Precision,
                    Scale = claimable.Scale,
                    OutputTarget = claimable
                },
                StringValue = format,
                Expression = expression
            };
            return;
        }

        if (_count >= _holes.Length) GrowBuffer();
        _holes[_count++] = new PendingHole
        {
            IsLiteral = false,
            ObjectValue = SqlBoxCache.Box(value),
            ClrType = typeof(T),
            StringValue = format,
            Expression = expression
        };
    }

    /// <summary>
    /// Captures a stack-only <see cref="SqlQueryInputParameter{T}"/> without boxing the wrapper struct.
    /// </summary>
    public void AppendFormatted<T>(SqlQueryInputParameter<T> param, string? format = null, [CallerArgumentExpression("param")] string? expression = null)
    {
        if (_count >= _holes.Length) GrowBuffer();

        SqlQueryParameterMetadata? metadata =
            param.DbType.HasValue || param.Size.HasValue || param.Precision.HasValue || param.Scale.HasValue
                ? new SqlQueryParameterMetadata
                {
                    Direction = ParameterDirection.Input,
                    DbType = param.DbType,
                    Size = param.Size,
                    Precision = param.Precision,
                    Scale = param.Scale
                }
                : null;

        _holes[_count++] = new PendingHole
        {
            IsLiteral = false,
            ObjectValue = SqlBoxCache.Box(param.Value),
            ClrType = typeof(T),
            Metadata = metadata,
            StringValue = format,
            Expression = expression
        };
    }

    /// <summary>
    /// Captures a <see cref="SqlQueryOutputParameter{T}"/> handle for Output, InputOutput, or ReturnValue binding.
    /// </summary>
    public void AppendFormatted<T>(SqlQueryOutputParameter<T> param, string? format = null, [CallerArgumentExpression("param")] string? expression = null)
    {
        ArgumentNullException.ThrowIfNull(param);
        param.ClaimForQueryHole();
        if (_count >= _holes.Length) GrowBuffer();

        _holes[_count++] = new PendingHole
        {
            IsLiteral = false,
            ObjectValue = param.Direction == ParameterDirection.InputOutput ? param.Value : null,
            ClrType = typeof(T),
            Metadata = new SqlQueryParameterMetadata
            {
                Direction = param.Direction,
                DbType = param.DbType,
                Size = param.Size,
                Precision = param.Precision,
                Scale = param.Scale,
                OutputTarget = param
            },
            StringValue = format,
            Expression = expression
        };
    }

    private void GrowBuffer()
    {
        int newSize = _holes.Length * 2;
        var newArray = ArrayPool<PendingHole>.Shared.Rent(newSize);
        _holes.AsSpan(0, _count).CopyTo(newArray);
        _holes.AsSpan(0, _count).Clear();
        ArrayPool<PendingHole>.Shared.Return(_holes);
        _holes = newArray;
    }

    /// <summary>
    /// Retrieves the raw, unevaluated object passed into the interpolation hole.
    /// </summary>
    public object? GetRawObject(int formattedHoleIndex)
    {
        int holeCount = 0;
        for (int i = 0; i < _count; i++)
        {
            ref var hole = ref _holes[i];
            if (!hole.IsLiteral)
            {
                if (holeCount == formattedHoleIndex)
                {
                    var value = hole.ObjectValue;
                    if (value is ISqlRenderModifier modifier)
                    {
                        return modifier.Value;
                    }
                    return value;
                }
                holeCount++;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(formattedHoleIndex), "AOT requested a hole index that does not exist in the handler.");
    }

    /// <summary>
    /// Registers a scalar or wrapped parameter hole directly into <paramref name="context"/>
    /// using the compile-time CLR type <typeparamref name="T"/>, returning the assigned parameter placeholder.
    /// Reuses the already-boxed <see cref="PendingHole.ObjectValue"/> to avoid double-boxing value types.
    /// Used exclusively by AOT interceptors.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public string RegisterParameter<T>(int formattedHoleIndex, ISqlContext context)
    {
        ref var hole = ref GetHoleRef(formattedHoleIndex);

        if (context is SqlContext sc)
            return sc.AddPreboxedParameter<T>(hole.ObjectValue, hole.Metadata);

        if (hole.Metadata is not null && context is ISqlContextInternal internalCtx)
            return internalCtx.AddParameter(hole.ObjectValue, typeof(T), hole.Metadata);

        return context.AddParameter(hole.ObjectValue, typeof(T));
    }

    /// <summary>
    /// Registers all elements of a scalar collection hole directly into <paramref name="builder"/>'s context
    /// and appends the formatted placeholder list onto the direct-render fast path without allocating
    /// intermediate <see cref="SqlSegment"/> or <see cref="SqlRawCollectionFragment"/> instances.
    /// Used exclusively by AOT interceptors.
    /// </summary>
    /// <typeparam name="TCollection">The compile-time collection type of the interpolation hole.</typeparam>
    /// <typeparam name="TElement">The compile-time scalar element type of the collection.</typeparam>
    /// <param name="formattedHoleIndex">The zero-based index of the formatted interpolation hole.</param>
    /// <param name="builder">The active generator builder receiving the parameter placeholders.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void AppendScalarCollection<TCollection, TElement>(int formattedHoleIndex, ISqlGeneratorBuilder builder)
    {
        ref var hole = ref GetHoleRef(formattedHoleIndex);
        if (hole.Metadata is not null)
        {
            builder.AppendSegment(EvaluateHole(ref hole));
            return;
        }

        var raw = hole.ObjectValue;
        var ctx = builder.Context;

        if (raw is TElement[] array && typeof(TElement) != typeof(byte))
        {
            AppendScalarSpan<TElement>(array, ctx, builder);
            return;
        }

        if (raw is not null && raw.GetType() == typeof(List<TElement>))
        {
            AppendScalarSpan<TElement>(CollectionsMarshal.AsSpan(Unsafe.As<List<TElement>>(raw)), ctx, builder);
            return;
        }

        if (raw is null or string or byte[])
        {
            string singlePlaceholder = ctx.AddParameter(raw, raw?.GetType() ?? hole.ClrType ?? typeof(TCollection));
            builder.AppendParameterPlaceholder(singlePlaceholder);
            return;
        }

        if (raw is ISqlFragment or ISqlRenderModifier or ISqlEntityBase or ISqlExpandable)
        {
            builder.AppendSegment(EvaluateHole(ref hole));
            return;
        }

        if (raw is IReadOnlyList<TElement> roList)
        {
            int count = roList.Count;
            if (count == 0) return;
            if (count == 1)
            {
                builder.AppendParameterPlaceholder(ctx.AddParameter<TElement>(roList[0]));
                return;
            }

            if (ctx is SqlContext concreteRoCtx)
                concreteRoCtx.EnsureParameterCapacity(count);

            string separator = SqlContext.ResolveCollectionSeparator(ctx.Options);
            var vsb = new ValueStringBuilder(stackalloc char[256]);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) vsb.Append(separator);
                    vsb.Append(ctx.AddParameter<TElement>(roList[i]));
                }
                builder.AppendRaw(vsb.ToString());
            }
            finally
            {
                vsb.Dispose();
            }
            return;
        }

        if (raw is IEnumerable<TElement> enumerable)
        {
            if (raw is ICollection<TElement> coll)
            {
                int count = coll.Count;
                if (count == 0) return;
                if (ctx is SqlContext concreteCollCtx)
                    concreteCollCtx.EnsureParameterCapacity(count);
            }

            string? separator = null;
            var vsb = new ValueStringBuilder(stackalloc char[256]);
            try
            {
                int index = 0;
                string? firstParam = null;
                foreach (TElement item in enumerable)
                {
                    string paramName = ctx.AddParameter<TElement>(item);
                    if (index == 0)
                    {
                        firstParam = paramName;
                    }
                    else
                    {
                        if (index == 1)
                        {
                            separator = SqlContext.ResolveCollectionSeparator(ctx.Options);
                            vsb.Append(firstParam!);
                        }
                        vsb.Append(separator!);
                        vsb.Append(paramName);
                    }
                    index++;
                }

                if (index == 1)
                    builder.AppendParameterPlaceholder(firstParam!);
                else if (index > 1)
                    builder.AppendRaw(vsb.ToString());
            }
            finally
            {
                vsb.Dispose();
            }
            return;
        }

        builder.AppendSegment(EvaluateHole(ref hole));
    }

    private static void AppendScalarSpan<TElement>(ReadOnlySpan<TElement> span, ISqlContext ctx, ISqlGeneratorBuilder builder)
    {
        int count = span.Length;
        if (count == 0) return;
        if (count == 1)
        {
            builder.AppendParameterPlaceholder(ctx.AddParameter<TElement>(span[0]));
            return;
        }

        if (ctx is SqlContext concreteCtx)
        {
            builder.AppendRaw(concreteCtx.AddScalarParametersAndJoin<TElement>(span));
            return;
        }

        string separator = SqlContext.ResolveCollectionSeparator(ctx.Options);
        var vsb = new ValueStringBuilder(stackalloc char[256]);
        try
        {
            for (int i = 0; i < count; i++)
            {
                if (i > 0) vsb.Append(separator);
                vsb.Append(ctx.AddParameter<TElement>(span[i]));
            }
            builder.AppendRaw(vsb.ToString());
        }
        finally
        {
            vsb.Dispose();
        }
    }

    /// <summary>
    /// Clears and returns the pooled hole buffer after AOT interception completes.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void Release()
    {
        if (_holes is not null)
        {
            _holes.AsSpan(0, _count).Clear();
            ArrayPool<PendingHole>.Shared.Return(_holes);
            _holes = null!;
            _count = 0;
        }
    }

    /// <summary>
    /// Evaluates a specific formatted hole on demand. Used exclusively by the AOT interceptor.
    /// </summary>
    public SqlSegment GetSegment(int formattedHoleIndex) => EvaluateHole(ref GetHoleRef(formattedHoleIndex));

    private ref PendingHole GetHoleRef(int formattedHoleIndex)
    {
        int holeCount = 0;
        for (int i = 0; i < _count; i++)
        {
            ref var hole = ref _holes[i];
            if (!hole.IsLiteral)
            {
                if (holeCount == formattedHoleIndex)
                    return ref hole;
                holeCount++;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(formattedHoleIndex), "AOT requested a hole index that does not exist in the handler.");
    }

    /// <summary>
    /// Evaluates all accumulated holes into <paramref name="destination"/> and clears/returns the pooled buffer.
    /// </summary>
    internal void TransferSegments(List<SqlSegment> destination)
    {
        for (int i = 0; i < _count; i++)
        {
            ref var hole = ref _holes[i];
            if (hole.IsLiteral)
            {
                destination.Add(new SqlSegment(SqlSegmentType.Literal, hole.StringValue!));
            }
            else
            {
                var segment = EvaluateHole(ref hole);

                if (segment.Type == SqlSegmentType.Raw && segment.Value is SqlSegmentCollectionFragment collection)
                {
                    string indent = string.Empty;
                    if (destination.Count > 0)
                    {
                        var prev = destination[^1];
                        if (prev.Type == SqlSegmentType.Literal || prev.Type == SqlSegmentType.Raw)
                            indent = SqlIndentationHelper.ExtractTrailingLineIndent(prev.Value?.ToString());
                    }

                    foreach (var innerSeg in collection.Segments)
                    {
                        if (indent.Length > 0
                            && (innerSeg.Type == SqlSegmentType.Literal || innerSeg.Type == SqlSegmentType.Raw)
                            && innerSeg.Value is string s && s.Contains('\n'))
                        {
                            destination.Add(new SqlSegment(innerSeg.Type, SqlIndentationHelper.ApplyIndent(s, indent), innerSeg.RenderMode, innerSeg.Tags));
                        }
                        else
                        {
                            destination.Add(innerSeg);
                        }
                    }
                }
                else
                {
                    destination.Add(segment);
                }
            }
        }

        if (_holes != null)
        {
            _holes.AsSpan(0, _count).Clear();
            ArrayPool<PendingHole>.Shared.Return(_holes);
            _holes = null!;
        }
    }

    private SqlSegment EvaluateHole(ref PendingHole hole)
    {
        // Fast path: db.Parameter(...) / db.ParameterOut<T>() holes carry explicit metadata and are guaranteed scalars.
        if (hole.Metadata is not null)
        {
            var metaClrType = hole.ClrType ?? hole.ObjectValue?.GetType() ?? typeof(object);
            return new SqlSegment(SqlSegmentType.Parameter, hole.ObjectValue)
            {
                ClrType = metaClrType,
                Metadata = hole.Metadata
            };
        }

        var value = hole.ObjectValue;
        var format = hole.StringValue;
        var expression = hole.Expression;
        SqlRenderMode? explicitMode = null;

        if (value is ISqlRenderModifier modifier)
        {
            value = modifier.Value;
            explicitMode = modifier.Mode;
            
            if (!string.IsNullOrEmpty(modifier.OriginalExpression))
            {
                expression = modifier.OriginalExpression;
            }
            else if (!string.IsNullOrEmpty(expression))
            {
                int lastDot = expression!.LastIndexOf('.');
                if (lastDot > 0)
                {
                    expression = expression.Substring(0, lastDot);
                }
            }
        }

        if (value is ISqlFragment frag)
        {
            return _builder.ProcessValue(frag);
        }

        if (!string.IsNullOrEmpty(expression))
        {
            int dotIndex = expression!.IndexOf('.');
            if (dotIndex == -1)
            {
                if (_builder.TryGetScopedVariable(expression, out var tableEntity))
                {
                    if (tableEntity is ISqlQuery queryEntity && tableEntity is ISqlEntityBase queryEntityBase)
                    {
                        var resolvedMode = explicitMode ?? format switch
                        {
                            "alias" => SqlRenderMode.AliasOnly,
                            "base"  => SqlRenderMode.BaseName,
                            "decl"  => SqlRenderMode.Declaration,
                            _       => null
                        };

                        if (resolvedMode == SqlRenderMode.AliasOnly || resolvedMode == SqlRenderMode.BaseName)
                        {
                            var refSegment = _builder.ProcessValue(queryEntityBase.Reference);
                            return new SqlSegment(refSegment.Type, refSegment.Value, resolvedMode, refSegment.Tags);
                        }
                        else if (resolvedMode == SqlRenderMode.Declaration || (resolvedMode == null && _builder.Context.Options.Value.EntityAutoAliasing))
                        {
                            if (string.IsNullOrEmpty(queryEntityBase.Reference.Alias) && queryEntityBase.Reference is ISqlAliasable aliasable)
                            {
                                aliasable.Alias = expression;
                                aliasable.IsAliasQuoted = true;
                            }
                            var declFragment = new SqlSubqueryDeclarationFragment(queryEntity);
                            return _builder.ProcessValue(declFragment);
                        }
                        
                        return _builder.ProcessValue((ISqlFragment)queryEntity);
                    }
                    
                    ISqlEntityBase? standardEntityBase = tableEntity as ISqlEntityBase;
                    if (tableEntity is ISqlDeclaration decl)
                    {
                        standardEntityBase = decl.Entity;
                    }

                    if (standardEntityBase != null)
                    {
                        SqlRenderMode? mode = explicitMode ?? format switch
                        {
                            "decl"  => SqlRenderMode.Declaration,
                            "alias" => SqlRenderMode.AliasOnly,
                            "base"  => SqlRenderMode.BaseName,
                            _       => null
                        };
                        
                        if (mode == SqlRenderMode.Declaration || (mode == null && format == null && _builder.Context.Options.Value.EntityAutoAliasing))
                        {
                            mode = SqlRenderMode.Declaration;
                            if (string.IsNullOrEmpty(standardEntityBase.Reference.Alias) && standardEntityBase.Reference is ISqlAliasable aliasable)
                            {
                                aliasable.Alias = expression;
                                aliasable.IsAliasQuoted = true;
                            }
                        }

                        if (mode == SqlRenderMode.AliasOnly)
                        {
                            var refSegment = _builder.ProcessValue(standardEntityBase.Reference);
                            return new SqlSegment(refSegment.Type, refSegment.Value, mode.Value, refSegment.Tags);
                        }

                        var segmentResult = _builder.ProcessValue(tableEntity);
                        if (mode != null)
                        {
                            segmentResult = new SqlSegment(segmentResult.Type, segmentResult.Value, mode.Value, segmentResult.Tags);
                        }
                        return segmentResult;
                    }
                }
            }
            else if (dotIndex > 0 && expression.LastIndexOf('.') == dotIndex)
            {
                var varName = expression.Substring(0, dotIndex);
                var propertyName = expression.Substring(dotIndex + 1);

                if (_builder.TryGetScopedVariable(varName, out var entity))
                {
                    ISqlEntityBase? entityBase = entity as ISqlEntityBase;
                    if (entity is ISqlDeclaration innerDecl)
                    {
                        entityBase = innerDecl.Entity;
                    }

                    if (entityBase != null)
                    {
                        var meta = SqlMetadataRegistry.GetMetadata(entityBase.ModelType);
                        var memberMeta = meta.Columns.Keys.FirstOrDefault(k => k.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase));
                        string physicalColumnName = memberMeta != null ? meta.Columns[memberMeta] : propertyName;

                        var columnRef = new SqlColumnReference(entityBase.Reference, physicalColumnName, propertyName, memberMeta?.PropertyType);

                        SqlRenderMode? mode = explicitMode ?? format switch
                        {
                            "col"   => SqlRenderMode.BaseName,
                            "alias" => SqlRenderMode.AliasOnly,
                            "base"  => SqlRenderMode.BaseName,
                            _       => null
                        };

                        var segmentResult = _builder.ProcessValue(columnRef);
                        if (mode != null)
                        {
                            segmentResult = new SqlSegment(segmentResult.Type, segmentResult.Value, mode, segmentResult.Tags);
                        }
                        return segmentResult;
                    }
                }
            }
        }

        var plainClrType = hole.ClrType ?? value?.GetType() ?? typeof(object);
        return _builder.ProcessValue(value, plainClrType, null);
    }
}

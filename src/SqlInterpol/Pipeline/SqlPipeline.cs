using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

/// <summary>
/// The orchestrator that executes preprocessing and segment rewriting before final rendering.
/// </summary>
public class SqlPipeline(ISqlSegmentPreprocessor preprocessor, IEnumerable<ISqlSegmentRewriter> rewriters)
{
    private readonly ISqlSegmentPreprocessor _preprocessor = preprocessor;
    private readonly ISqlSegmentRewriter[] _rewriters = rewriters.ToArray();

    /// <summary>
    /// Preprocesses and refines raw SQL segments into a finalized, dialect-ready sequence.
    /// </summary>
    public IReadOnlyList<SqlSegment> Process(IReadOnlyList<SqlSegment> rawSegments, ISqlContext context)
    {
        // 1. Preprocessing & Tagging
        var segments = _preprocessor.Process(rawSegments, context);

        // 2. Generate O(1) State Snapshot
        var state = new SqlPipelineState(segments, context);

        // 3. Execute Segment Transformations
        for (int i = 0; i < _rewriters.Length; i++)
        {
            var rewriter = _rewriters[i];

            // Nanosecond bypass
            if (!rewriter.IsApplicable(state)) continue;

            segments = rewriter.Rewrite(segments, context);
        }

        return segments;
    }

    /// <summary>
    /// Allocation-free internal pipeline entry point that reuses per-builder preprocessor and pipeline state buffers.
    /// </summary>
    internal static IReadOnlyList<SqlSegment> ProcessInternal(
        IReadOnlyList<SqlSegment> rawSegments,
        ISqlContext context,
        ISqlSegmentPreprocessor preprocessor,
        IList<ISqlSegmentRewriter> rewriters,
        ref SqlPreprocessorState? reusablePreprocessorState,
        ref SqlPipelineState? reusablePipelineState)
    {
        IReadOnlyList<SqlSegment> segments;
        if (preprocessor is SqlSegmentPreprocessor defaultPreprocessor)
        {
            if (reusablePreprocessorState is null)
                reusablePreprocessorState = new SqlPreprocessorState(context, rawSegments.Count + 10);
            else
                reusablePreprocessorState.Reset(context);

            segments = defaultPreprocessor.Process(rawSegments, reusablePreprocessorState);
        }
        else
        {
            segments = preprocessor.Process(rawSegments, context);
        }

        if (reusablePipelineState is null)
            reusablePipelineState = new SqlPipelineState(segments, context);
        else
            reusablePipelineState.Reset(segments, context);

        for (int i = 0; i < rewriters.Count; i++)
        {
            var rewriter = rewriters[i];
            if (!rewriter.IsApplicable(reusablePipelineState)) continue;

            segments = rewriter.Rewrite(segments, context);
        }

        return segments;
    }
}

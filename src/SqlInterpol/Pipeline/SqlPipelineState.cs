using SqlInterpol.Configuration;
using SqlInterpol.Segments;

namespace SqlInterpol.Pipeline;

/// <summary>
/// Internal implementation of the pipeline state tracker.
/// </summary>
internal sealed class SqlPipelineState : ISqlPipelineState
{
    private HashSet<string>? _tags;

    public ISqlContext Context { get; private set; }

    public SqlPipelineState(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        Context = context;
        PopulateTags(segments);
    }

    internal void Reset(IReadOnlyList<SqlSegment> segments, ISqlContext context)
    {
        Context = context;
        _tags?.Clear();
        PopulateTags(segments);
    }

    private void PopulateTags(IReadOnlyList<SqlSegment> segments)
    {
        for (int i = 0; i < segments.Count; i++)
        {
            var tags = segments[i].Tags;
            if (tags is { Length: > 0 })
            {
                var set = _tags ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int j = 0; j < tags.Length; j++)
                {
                    set.Add(tags[j]);
                }
            }
        }
    }

    public bool HasTag(string tag) => _tags is not null && _tags.Contains(tag);
}

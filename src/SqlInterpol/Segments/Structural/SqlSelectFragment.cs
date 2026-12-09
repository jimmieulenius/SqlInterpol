using SqlInterpol.Configuration;

namespace SqlInterpol.Segments;

/// <summary>
/// Renders a SELECT (or SELECT DISTINCT) clause, joining projected columns with
/// layout-aware formatting.
/// </summary>
public class SqlSelectFragment : ISqlFragment
{
    private readonly SqlCollectionFragment _collection;
    private readonly string _keyword;

    /// <summary>Gets the list of projected column fragments.</summary>
    public IReadOnlyList<ISqlFragment> Columns { get; }

    internal string Keyword => _keyword;

    internal ISqlFragment CreatePostTopColumnsFragment() => new PostTopColumnsFragment(_collection);

    private sealed class PostTopColumnsFragment(SqlCollectionFragment collection) : ISqlFragment
    {
        public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
        {
            var cols = collection.ToSql(context, mode);
            return context.Options.CollectionLayout == SqlCollectionLayout.Vertical ? $"){cols}" : $") {cols}";
        }
    }

    /// <summary>
    /// Initializes a new <see cref="SqlSelectFragment"/>.
    /// </summary>
    /// <param name="columns">The column projections to include in the SELECT list.</param>
    /// <param name="isDistinct">When <see langword="true"/>, emits <c>SELECT DISTINCT</c>.</param>
    public SqlSelectFragment(IEnumerable<ISqlFragment> columns, bool isDistinct = false)
    {
        Columns = columns.ToList();
        _collection = new SqlCollectionFragment(Columns);
        _keyword = isDistinct ? $"{SqlKeyword.Select} {SqlKeyword.Distinct}" : SqlKeyword.Select.Value;
    }

    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode renderMode = SqlRenderMode.Default)
    {
        var columnsSql = _collection.ToSql(context, renderMode);
        
        if (context.Options.CollectionLayout == SqlCollectionLayout.Vertical)
        {
            return $"{_keyword}{columnsSql}";
        }
        
        return $"{_keyword} {columnsSql}";
    }
}
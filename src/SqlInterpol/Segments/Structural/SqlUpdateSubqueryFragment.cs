using SqlInterpol.Configuration;

namespace SqlInterpol.Segments;

/// <summary>
/// Represents an inline updatable subquery statement view block (e.g., UPDATE (SELECT ...) AS alias SET ...).
/// </summary>
/// <param name="subquery">The nested query targeted for update.</param>
/// <param name="alias">The assigned alias.</param>
/// <param name="setClause">The SET clause.</param>
/// <param name="whereClause">The optional WHERE clause.</param>
public class SqlUpdateSubqueryFragment(ISqlQueryFragment subquery, string alias, ISqlFragment setClause, ISqlFragment? whereClause)
    : ISqlFragment, ISqlFeatureRequirement
{
    /// <inheritdoc />
    public SqlFeature RequiredFeature => SqlFeature.UpdatableInlineViews;

    /// <inheritdoc />
    public string FeatureName => "UPDATE against an inline subquery";

    /// <summary>Gets the inline subquery.</summary>
    public ISqlQueryFragment Subquery { get; } = subquery;

    /// <summary>Gets the assigned alias.</summary>
    public string Alias { get; } = alias;

    /// <summary>Gets the SET clause.</summary>
    public ISqlFragment SetClause { get; } = setClause;

    /// <summary>Gets the optional WHERE clause.</summary>
    public ISqlFragment? WhereClause { get; } = whereClause;

    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default)
    {
        return context.Dialect.RenderFragment(this, context);
    }
}

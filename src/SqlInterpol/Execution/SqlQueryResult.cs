namespace SqlInterpol;

/// <summary>
/// The immutable result of building a query: the rendered SQL text and its bound parameters.
/// When the result contains output parameters (check <see cref="SqlQueryParameter.IsOutput"/>),
/// treat it as a single-execution artifact and do not reuse concurrently across threads.
/// </summary>
public sealed class SqlQueryResult
{
    /// <summary>Gets the rendered SQL string with dialect-appropriate parameter placeholders.</summary>
    public string Sql { get; }

    /// <summary>Gets the ordered, zero-allocation collection of compiled SQL parameters.</summary>
    public SqlQueryParameterCollection Parameters { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlQueryResult"/> class.
    /// </summary>
    /// <param name="sql">The rendered SQL string.</param>
    /// <param name="parameters">The compiled parameter collection.</param>
    public SqlQueryResult(string sql, SqlQueryParameterCollection parameters)
    {
        Sql = sql;
        Parameters = parameters;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlQueryResult"/> class with no parameters.
    /// </summary>
    /// <param name="sql">The rendered SQL string.</param>
    public SqlQueryResult(string sql)
    {
        Sql = sql;
        Parameters = SqlQueryParameterCollection.Empty;
    }

    /// <inheritdoc />
    public override string ToString() => Sql;
}

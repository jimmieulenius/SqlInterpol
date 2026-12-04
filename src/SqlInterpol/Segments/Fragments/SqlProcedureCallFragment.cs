using SqlInterpol.Configuration;

namespace SqlInterpol.Segments;

/// <summary>
/// Represents a dialect-agnostic stored procedure invocation (<c>CALL procedure(arguments)</c>)
/// rendered into native syntax by <see cref="Dialects.ISqlDialect.RenderFragment"/>.
/// </summary>
public sealed class SqlProcedureCallFragment(
    SqlSegmentCollectionFragment procedure,
    SqlSegmentCollectionFragment arguments) : ISqlFragment
{
    /// <summary>Gets the segments representing the target procedure name (including optional schema).</summary>
    public SqlSegmentCollectionFragment Procedure { get; } = procedure;

    /// <summary>Gets the segments representing the procedure arguments inside parentheses.</summary>
    public SqlSegmentCollectionFragment Arguments { get; } = arguments;

    /// <inheritdoc />
    public string ToSql(ISqlContext context, SqlRenderMode mode = SqlRenderMode.Default) =>
        context.Dialect.RenderFragment(this, context);

    /// <inheritdoc />
    public override string ToString()
    {
        var proc = string.Concat(Procedure.Segments.Select(s => s.Value?.ToString())).Trim();
        var args = string.Concat(Arguments.Segments.Select(s => s.Value?.ToString()));
        return $"CALL {proc}({args})";
    }
}

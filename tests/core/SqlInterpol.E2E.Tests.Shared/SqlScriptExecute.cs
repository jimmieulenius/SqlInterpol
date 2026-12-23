namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Represents a database seed or post-execution verification definition for an E2E test case.
/// </summary>
public sealed record SqlScriptExecute
{
    /// <summary>
    /// Gets the relative path, inline SQL string, or optional skip reason.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets the kind of SQL operation represented by <see cref="Value"/>.
    /// </summary>
    public SqlScriptExecuteKind Kind { get; }

    private SqlScriptExecute(string value, SqlScriptExecuteKind kind)
    {
        Value = value;
        Kind = kind;
    }

    /// <summary>
    /// Indicates that no test-specific script is required beyond database reset
    /// and any optional suite-level <c>$Init</c> scripts.
    /// </summary>
    public static SqlScriptExecute None { get; } = new(string.Empty, SqlScriptExecuteKind.None);

    /// <summary>
    /// Targets a script or folder inside <c>Db/Scripts/Seed</c>.
    /// </summary>
    /// <param name="name">The seed script name or subfolder name under <c>Db/Scripts/Seed</c>.</param>
    /// <returns>A new <see cref="SqlScriptExecute"/> targeting the seed path.</returns>
    public static SqlScriptExecute Seed(string name) => Path(SqlScriptExecutePath.Seed(name));

    /// <summary>
    /// Targets a verification query script inside <c>Db/Scripts/Verify</c>.
    /// </summary>
    /// <param name="name">The verification script name under <c>Db/Scripts/Verify</c>.</param>
    /// <returns>A new <see cref="SqlScriptExecute"/> targeting the verification script path.</returns>
    public static SqlScriptExecute Verify(string name) => Path(SqlScriptExecutePath.Verify(name));

    /// <summary>
    /// Creates an execution target from a relative file or folder inside the suite's <c>Db/Scripts</c> directory.
    /// When targeting a folder, <c>.sql</c> files execute in case-insensitive ordinal filename order
    /// (use numeric prefixes such as <c>001_CreateTable.sql</c>, <c>002_InsertData.sql</c>).
    /// </summary>
    /// <param name="relativePath">The relative folder or <c>.sql</c> file path under <c>Db/Scripts</c>.</param>
    /// <returns>A new <see cref="SqlScriptExecute"/> targeting the specified path.</returns>
    public static SqlScriptExecute Path(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        return new(relativePath, SqlScriptExecuteKind.Path);
    }

    /// <summary>
    /// Creates an execution target from an inline SQL statement.
    /// </summary>
    /// <param name="sql">The inline SQL script or query to execute.</param>
    /// <returns>A new <see cref="SqlScriptExecute"/> containing the inline SQL.</returns>
    public static SqlScriptExecute Inline(string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        return new(sql, SqlScriptExecuteKind.Inline);
    }

    /// <summary>
    /// Explicitly opts a test case out of live E2E database execution
    /// (for example, when verifying builder-time exception cases that never reach the database).
    /// </summary>
    /// <param name="reason">An optional explanation documenting why E2E execution is skipped.</param>
    /// <returns>A new <see cref="SqlScriptExecute"/> marked as skipped.</returns>
    public static SqlScriptExecute Skip(string reason = "") =>
        new(reason ?? string.Empty, SqlScriptExecuteKind.Skip);
}
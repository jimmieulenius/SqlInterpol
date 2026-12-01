namespace SqlInterpol.Testing.Xunit;

/// <summary>
/// Represents a database seed definition for an E2E test case.
/// </summary>
public sealed record SqlTestDbSeed
{
    /// <summary>
    /// Gets the relative path, inline SQL string, or optional skip reason.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets the kind of seed represented by <see cref="Value"/>.
    /// </summary>
    public SqlSeedKind Kind { get; }

    private SqlTestDbSeed(string value, SqlSeedKind kind)
    {
        Value = value;
        Kind = kind;
    }

    /// <summary>
    /// Indicates that no test-specific seed script is required beyond database reset
    /// and any optional suite-level <c>$Init</c> scripts.
    /// </summary>
    public static SqlTestDbSeed None { get; } = new(string.Empty, SqlSeedKind.None);

    /// <summary>
    /// Creates a seed targeting a relative file or folder inside the suite's <c>Db/Scripts</c> directory.
    /// When targeting a folder, <c>.sql</c> files execute in case-insensitive ordinal filename order
    /// (use numeric prefixes such as <c>001_CreateTable.sql</c>, <c>002_InsertData.sql</c>).
    /// </summary>
    /// <param name="relativePath">The folder name or <c>.sql</c> file name.</param>
    /// <returns>A new <see cref="SqlTestDbSeed"/> instance.</returns>
    public static SqlTestDbSeed Path(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        return new(relativePath, SqlSeedKind.Path);
    }

    /// <summary>
    /// Creates a seed from an inline SQL statement.
    /// </summary>
    /// <param name="sql">The SQL script to execute.</param>
    /// <returns>A new <see cref="SqlTestDbSeed"/> instance.</returns>
    public static SqlTestDbSeed Inline(string sql)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        return new(sql, SqlSeedKind.Inline);
    }

    /// <summary>
    /// Explicitly opts a test case out of live E2E database execution
    /// (for example, when verifying builder-time exception cases that never reach the database).
    /// </summary>
    /// <param name="reason">An optional explanation documenting why E2E execution is skipped.</param>
    /// <returns>A new <see cref="SqlTestDbSeed"/> instance marked as skipped.</returns>
    public static SqlTestDbSeed Skip(string reason = "") =>
        new(reason ?? string.Empty, SqlSeedKind.Skip);
}
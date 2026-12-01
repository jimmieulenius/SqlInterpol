namespace SqlInterpol.Testing.Xunit;

/// <summary>
/// Specifies how an E2E database seed should be resolved and executed.
/// </summary>
public enum SqlSeedKind
{
    /// <summary>
    /// Indicates that no seeding should be performed.
    /// </summary>
    None,

    /// <summary>
    /// Resolves a relative <c>.sql</c> file or directory under <c>Db/Scripts</c>.
    /// </summary>
    Path,

    /// <summary>
    /// Executes an inline SQL script string.
    /// </summary>
    Inline,

    /// <summary>
    /// Explicitly skips database reset, seeding, and live query execution for the test case.
    /// </summary>
    Skip
}
namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Specifies how an E2E database seed or post-execution verification script should be resolved and executed.
/// </summary>
public enum SqlScriptExecuteKind
{
    /// <summary>
    /// Indicates that no test-specific script should be executed beyond database reset
    /// and any optional suite-level <c>$Init</c> scripts.
    /// </summary>
    None,

    /// <summary>
    /// Resolves a relative <c>.sql</c> file or directory under <c>Db/Scripts</c>.
    /// </summary>
    Path,

    /// <summary>
    /// Executes an inline SQL script or verification query string.
    /// </summary>
    Inline,

    /// <summary>
    /// Explicitly skips database reset, seeding, verification, and live query execution for the test case.
    /// </summary>
    Skip
}
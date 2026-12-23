using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Encapsulates the seed script, expected database assertions, and optional post-execution verification query
/// for a single end-to-end (E2E) test case.
/// </summary>
/// <param name="Seed">The database seed configuration, or <see cref="SqlScriptExecute.Skip"/> to opt out of live execution.</param>
/// <param name="ExpectedData">The expected database results (columns, row count, and/or rows) to assert.</param>
/// <param name="Verify">An optional verification query executed after a mutation (<c>INSERT</c>, <c>UPDATE</c>, or <c>DELETE</c>) to verify persisted state.</param>
public sealed record SqlTestE2EConfig(
    SqlScriptExecute Seed,
    SqlTestDbData? ExpectedData = null,
    SqlScriptExecute? Verify = null)
{
    /// <summary>
    /// Creates a configuration that explicitly opts the test case out of live E2E database execution.
    /// </summary>
    /// <param name="reason">An optional explanation documenting why E2E execution is skipped.</param>
    /// <returns>A new <see cref="SqlTestE2EConfig"/> marked as skipped.</returns>
    /// <summary>
    /// Marks a test case whose specification expects a build-time exception (such as <see cref="SqlDialectException"/>).
    /// The fixture skips database setup while still executing and asserting the expected exception.
    /// </summary>
    public static SqlTestE2EConfig ExpectException { get; } = new(SqlScriptExecute.None);

    public static SqlTestE2EConfig Skip(string reason = "") =>
        new(SqlScriptExecute.Skip(reason));
}
namespace SqlInterpol.E2E.Tests.Shared;

/// <summary>
/// Builds relative paths under a suite's <c>Db/Scripts</c> directory for seed and verification scripts.
/// </summary>
public static class SqlScriptExecutePath
{
    /// <summary>
    /// The subfolder name under <c>Db/Scripts</c> containing test-specific seed scripts.
    /// </summary>
    public const string SeedFolder = "Seed";

    /// <summary>
    /// The subfolder name under <c>Db/Scripts</c> containing post-execution verification queries.
    /// </summary>
    public const string VerifyFolder = "Verify";

    /// <summary>
    /// Builds a relative path targeting a seed script or subfolder under <c>Db/Scripts/Seed</c>.
    /// </summary>
    /// <param name="name">The seed script file name or subfolder name.</param>
    /// <returns>The relative path under <c>Db/Scripts</c>.</returns>
    public static string Seed(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return Path.Combine(SeedFolder, name);
    }

    /// <summary>
    /// Builds a relative path targeting a verification query script under <c>Db/Scripts/Verify</c>.
    /// </summary>
    /// <param name="name">The verification script file name.</param>
    /// <returns>The relative path under <c>Db/Scripts</c>.</returns>
    public static string Verify(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return Path.Combine(VerifyFolder, name);
    }
}
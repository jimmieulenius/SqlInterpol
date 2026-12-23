using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SelectIntoExpectedData
{
    public static SqlTestDbData CopiedProducts { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        Data =
        [
            new { Id = 1, PROD_NAME = "Keyboard" },
            new { Id = 2, PROD_NAME = "Mouse" }
        ]
    };
}

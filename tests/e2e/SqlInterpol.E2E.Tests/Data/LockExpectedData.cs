using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class LockExpectedData
{
    public static SqlTestDbData LockedProduct { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 1,
        Data =
        [
            new { Id = 5, PROD_NAME = "LockedMonitor" }
        ]
    };
}

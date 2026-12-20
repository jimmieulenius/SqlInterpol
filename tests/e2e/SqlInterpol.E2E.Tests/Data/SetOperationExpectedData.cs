using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SetOperationExpectedData
{
    public static SqlTestDbData Intersect { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData Except { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData SelectUnionAll { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 2,
        Data =
        [
            new { Id = 1, PROD_NAME = "Keyboard" },
            new { Id = 2, PROD_NAME = "Mouse" }
        ]
    };
}

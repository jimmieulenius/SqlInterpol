using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class RenderExtensionExpectedData
{
    public static SqlTestDbData ProductRows { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 1,
        Data = [new { Id = 1, PROD_NAME = "Keyboard" }]
    };

    public static SqlTestDbData ProductNames { get; } = new()
    {
        Columns = ["PROD_NAME"],
        RowCount = 1,
        Data = [new { PROD_NAME = "Keyboard" }]
    };

    public static SqlTestDbData DroppedTableCount { get; } = new()
    {
        Columns = ["Remaining"],
        Data = [new { Remaining = 0 }]
    };
}

using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class FromSubqueryExpectedData
{
    public static SqlTestDbData FromSubquery { get; } = new()
    {
        Columns = ["Name", "TotalPrice"],
        RowCount = 1,
        Data = [new { Name = "Hardware", TotalPrice = 70.00m }]
    };
}

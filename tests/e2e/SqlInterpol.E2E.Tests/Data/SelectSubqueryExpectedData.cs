using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SelectSubqueryExpectedData
{
    public static SqlTestDbData SelectSubquery { get; } = new()
    {
        Columns = ["Id", "CategoryName"],
        RowCount = 1,
        Data = [new { Id = 2, CategoryName = "Premium" }]
    };
}

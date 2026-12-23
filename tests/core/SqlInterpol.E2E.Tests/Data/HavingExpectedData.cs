using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class HavingExpectedData
{
    public static SqlTestDbData SelectGroupByAndHaving { get; } = new()
    {
        Columns = ["CategoryId", "ProductCount"],
        RowCount = 1,
        Data = [new { CategoryId = 10, ProductCount = 6 }]
    };
}

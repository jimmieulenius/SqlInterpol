using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class RawExpectedData
{
    public static SqlTestDbData ComplexRawEmptyPage { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 0
    };

    public static SqlTestDbData WindowAvgRow { get; } = new()
    {
        Columns = ["PROD_NAME", "Price", "AvgCategoryPrice"],
        RowCount = 1,
        Data = [new { PROD_NAME = "Laptop", Price = 100.00m, AvgCategoryPrice = 100.00m }]
    };
}

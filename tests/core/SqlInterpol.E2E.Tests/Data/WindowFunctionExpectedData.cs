using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class WindowFunctionExpectedData
{
    public static SqlTestDbData Wysiwyg { get; } = new()
    {
        Columns = ["PROD_NAME", "CategoryTotal"],
        RowCount = 2,
        Data =
        [
            new { PROD_NAME = "Cable",  CategoryTotal = 30.00m },
            new { PROD_NAME = "Laptop", CategoryTotal = 150.00m }
        ]
    };

    public static SqlTestDbData Raw { get; } = new()
    {
        Columns = ["PROD_NAME", "Price", "AvgCategoryPrice"],
        RowCount = 1,
        Data =
        [
            new { PROD_NAME = "Laptop", Price = 120.00m, AvgCategoryPrice = 120.00m }
        ]
    };
}

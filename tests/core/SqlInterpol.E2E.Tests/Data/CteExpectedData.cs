using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.CteTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class CteExpectedData
{
    public static SqlTestDbData SelectWithCte { get; } = new()
    {
        Columns = ["Name", "TotalPrice"],
        RowCount = 1,
        Data = [new { Name = "Electronics", TotalPrice = 150.00m }]
    };

    public static SqlTestDbData SelectWithRecursiveCte { get; } = new()
    {
        Columns = ["n"],
        RowCount = 10,
        Data = Enumerable.Range(1, 10)
            .Select(val => (object)new { n = val })
            .ToArray()
    };

    public static SqlTestDbData SelectWithRawCte { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "IsActive", "CategoryId", "Price"],
        RowCount = 1,
        Data =
        [
            new Product { Id = 1, Name = "Laptop", IsActive = true, CategoryId = 1, Price = 120.00m }
        ]
    };
}

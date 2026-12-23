using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.InsertTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class InsertExpectedData
{
    public static SqlTestDbData SingleProduct { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, PROD_NAME = "Test Product", CategoryId = 5, Price = 19.99m }
        ]
    };

    public static SqlTestDbData ManualOrder { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id", "order_status", "Total"],
        Data =
        [
            new { Id = 1, order_status = "Manual", Total = 100.00m }
        ]
    };

    public static SqlTestDbData BulkProducts { get; } = new()
    {
        RowCount = 2,
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, PROD_NAME = "Prod1", CategoryId = 1, Price = 10m },
            new { Id = 2, PROD_NAME = "Prod2", CategoryId = 2, Price = 20m }
        ]
    };

    public static SqlTestDbData ReturningSingle { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id"],
        Data =
        [
            new { Id = 1 }
        ]
    };

    public static SqlTestDbData ReturningMultiple { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id", "PROD_NAME"],
        Data =
        [
            new { Id = 1, PROD_NAME = "Test Product" }
        ]
    };

    public static SqlTestDbData IgnoredPropertyProduct { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id", "PROD_NAME"],
        Data =
        [
            new ProductWithIgnoreModel { Id = 1, Name = "Gadget", RuntimeCacheToken = "OmitThisColumn" }
        ]
    };

    public static SqlTestDbData ComplexProductRow { get; } = new()
    {
        RowCount = 1,
        Columns = ["Id", "Name", "Status", "Category"],
        Data =
        [
            new { Id = 42, Name = "Mechanical Keyboard", Status = 1, Category = "Electronics" }
        ]
    };
}

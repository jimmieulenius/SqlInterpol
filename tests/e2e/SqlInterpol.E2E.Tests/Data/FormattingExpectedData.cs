using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class FormattingExpectedData
{
    public static SqlTestDbData ProductIdAndName { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 1,
        Data = [new { Id = 1, PROD_NAME = "Keyboard" }]
    };

    public static SqlTestDbData ProductIdOnly { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData InsertedOrder { get; } = new()
    {
        Columns = ["order_status", "Total"],
        RowCount = 1,
        Data = [new { order_status = "New", Total = 10.00m }]
    };

    public static SqlTestDbData UpdatedOrder { get; } = new()
    {
        Columns = ["order_status", "Total"],
        RowCount = 1,
        Data = [new { order_status = "Processing", Total = 50.00m }]
    };

    public static SqlTestDbData BulkInsertedProducts { get; } = new()
    {
        Columns = ["PROD_NAME", "CategoryId", "Price"],
        RowCount = 2,
        Data =
        [
            new { PROD_NAME = "Prod1", CategoryId = 1, Price = 10.00m },
            new { PROD_NAME = "Prod2", CategoryId = 2, Price = 20.00m }
        ]
    };

    public static SqlTestDbData FilteredOrders { get; } = new()
    {
        RowCount = 2
    };

    public static SqlTestDbData OrderedOrders { get; } = new()
    {
        Columns = ["Id", "order_status", "Total"],
        RowCount = 2,
        Data =
        [
            new { Id = 1, order_status = "Open",   Total = 10.00m },
            new { Id = 2, order_status = "Closed", Total = 20.00m }
        ]
    };
}

using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class UpdateExpectedData
{
    public static SqlTestDbData UpdatedOrders { get; } = new()
    {
        Columns = ["Id", "order_status", "Total"],
        Data =
        [
            new { Id = 42, order_status = "Shipped", Total = 99.99m },
            new { Id = 99, order_status = "Draft", Total = 10.00m }
        ]
    };

    public static SqlTestDbData MultiTableUpdatedProducts { get; } = new()
    {
        Columns = ["Id", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, CategoryId = 1, Price = 10.00m },
            new { Id = 2, CategoryId = 2, Price = 75.00m }
        ]
    };
}

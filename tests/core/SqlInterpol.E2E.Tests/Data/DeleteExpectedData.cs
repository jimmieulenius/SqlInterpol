using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class DeleteExpectedData
{
    public static SqlTestDbData RemainingOrders { get; } = new()
    {
        Columns = ["Id", "order_status", "Total"],
        RowCount = 1,
        Data =
        [
            new { Id = 99, order_status = "Shipped", Total = 80.00m }
        ]
    };

    public static SqlTestDbData RemainingProducts { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        RowCount = 1,
        Data =
        [
            new { Id = 2, PROD_NAME = "ActiveMouse", CategoryId = 20, Price = 19.99m }
        ]
    };
}

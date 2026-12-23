using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class UpdateAsExpectedData
{
    public static SqlTestDbData UpdatedOrders { get; } = new()
    {
        Columns = ["Id", "order_status", "Total"],
        Data =
        [
            new { Id = 1, order_status = "Shipped", Total = 99.99m },
            new { Id = 2, order_status = "Draft", Total = 10.00m }
        ]
    };
}

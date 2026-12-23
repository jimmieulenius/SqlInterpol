using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class DeleteAsExpectedData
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
}

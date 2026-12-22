using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class TemplateExpectedData
{
    public static SqlTestDbData OrdersForCustomer5 { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        RowCount = 2,
        Data =
        [
            new { Id = 20, CustomerId = 5 },
            new { Id = 10, CustomerId = 5 }
        ]
    };

    public static SqlTestDbData BulkInsertedOrders { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        RowCount = 2,
        Data =
        [
            new { Id = 101, CustomerId = 0 },
            new { Id = 102, CustomerId = 0 }
        ]
    };

    public static SqlTestDbData BatchUpdatedOrders { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        Data =
        [
            new { Id = 101, CustomerId = 500 },
            new { Id = 102, CustomerId = 501 },
            new { Id = 103, CustomerId = 5 }
        ]
    };

    public static SqlTestDbData RemainingOrdersAfterDelete { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        Data = [new { Id = 103, CustomerId = 5 }]
    };

    public static SqlTestDbData ManualInsertedOrder { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        RowCount = 1,
        Data = [new { Id = 101, CustomerId = 5 }]
    };

    public static SqlTestDbData ManualUpdatedOrders { get; } = new()
    {
        Columns = ["Id", "CustomerId"],
        RowCount = 1,
        Data =
        [
            new { Id = 101, CustomerId = 500 },
            new { Id = 102, CustomerId = 2 },
            new { Id = 103, CustomerId = 5 }
        ]
    };
}

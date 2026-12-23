using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.OrderByTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class OrderByExpectedData
{
    private static readonly string[] OrderColumns =
        ["Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at"];

    private static readonly OrderModel Row1 = new()
    {
        Id = 1,
        CustomerId = 10,
        Status = "Pending",
        Total = 50.00m,
        CategoryId = 1,
        CreatedAt = new DateTime(2025, 1, 2, 0, 0, 0)
    };

    private static readonly OrderModel Row2 = new()
    {
        Id = 2,
        CustomerId = 20,
        Status = "Shipped",
        Total = 150.00m,
        CategoryId = 2,
        CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0)
    };

    private static readonly OrderModel Row3 = new()
    {
        Id = 3,
        CustomerId = 30,
        Status = "Delivered",
        Total = 100.00m,
        CategoryId = 1,
        CreatedAt = new DateTime(2025, 1, 3, 0, 0, 0)
    };

    private static readonly OrderModel Row4TieTotal = new()
    {
        Id = 4,
        CustomerId = 40,
        Status = "Processing",
        Total = 100.00m,
        CategoryId = 2,
        CreatedAt = new DateTime(2025, 1, 4, 0, 0, 0)
    };

    private static readonly OrderModel Row4TieCreatedAt = new()
    {
        Id = 4,
        CustomerId = 40,
        Status = "Processing",
        Total = 200.00m,
        CategoryId = 2,
        CreatedAt = new DateTime(2025, 1, 2, 0, 0, 0)
    };

    public static SqlTestDbData EntityExpression { get; } = new()
    {
        Columns = OrderColumns,
        RowCount = 3,
        Data = [Row3, Row1, Row2]
    };

    public static SqlTestDbData WithCombiner { get; } = new()
    {
        Columns = OrderColumns,
        RowCount = 4,
        Data = [Row1, Row4TieTotal, Row3, Row2]
    };

    public static SqlTestDbData WithSqlRaw { get; } = new()
    {
        Columns = OrderColumns,
        RowCount = 3,
        Data = [Row2, Row3, Row1]
    };

    public static SqlTestDbData MixingTypedAndRaw { get; } = new()
    {
        Columns = OrderColumns,
        RowCount = 4,
        Data = [Row2, Row4TieCreatedAt, Row1, Row3]
    };
}

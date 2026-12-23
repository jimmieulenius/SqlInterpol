using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class StoredProcedureTranspilationExpectedData
{
    public static SqlTestDbData LoggedOrder { get; } = new()
    {
        Columns = ["order_id", "status"],
        Data = [new { order_id = 1, status = "Active" }]
    };

    public static SqlTestDbData OrderSummaryOutputs { get; } = new()
    {
        OutputParameters = ["Shipped", 149.95m]
    };

    public static SqlTestDbData DiscountedOrder { get; } = new()
    {
        Columns = ["order_id", "status"],
        Data = [new { order_id = 1, status = "Discounted" }],
        OutputParameters = [85.00m]
    };
}

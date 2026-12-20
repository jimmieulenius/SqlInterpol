using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class JoinExpectedData
{
    public static SqlTestDbData TwoEntities { get; } = new()
    {
        Columns = ["Id", "OrderId"],
        RowCount = 1,
        Data = [new { Id = 1, OrderId = 100 }]
    };
}

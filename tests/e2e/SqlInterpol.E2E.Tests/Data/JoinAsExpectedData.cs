using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class JoinAsExpectedData
{
    public static SqlTestDbData WithLiteralAliases { get; } = new()
    {
        Columns = ["Id", "OrderId"],
        RowCount = 1,
        Data = [new { Id = 1, OrderId = 100 }]
    };

    public static SqlTestDbData WithExplicitApiAliases { get; } = new()
    {
        Columns = ["Id", "OrderId"],
        RowCount = 1,
        Data = [new { Id = 1, OrderId = 100 }]
    };

    public static SqlTestDbData SelfJoin { get; } = new()
    {
        Columns = ["Id", "Id"],
        RowCount = 5
    };

    public static SqlTestDbData WithSqlEntityConfig { get; } = new()
    {
        Columns = ["Id", "OrderId"],
        RowCount = 1,
        Data = [new { Id = 1, OrderId = 100 }]
    };
}

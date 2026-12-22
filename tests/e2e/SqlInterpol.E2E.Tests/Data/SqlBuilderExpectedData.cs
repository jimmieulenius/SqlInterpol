using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SqlBuilderExpectedData
{
    public static SqlTestDbData ProductId { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData FluentOrder { get; } = new()
    {
        Columns = ["Id", "order_total"],
        RowCount = 1,
        Data = [new { Id = 1, order_total = 42.50m }]
    };
}

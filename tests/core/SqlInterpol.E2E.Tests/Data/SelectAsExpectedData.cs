using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SelectAsExpectedData
{
    public static SqlTestDbData LiteralProjection { get; } = new()
    {
        Columns = ["ProductId"],
        RowCount = 2,
        Data = [new { ProductId = 1 }, new { ProductId = 2 }]
    };

    public static SqlTestDbData RawColumnProjection { get; } = new()
    {
        Columns = ["ProductId"],
        RowCount = 2,
        Data = [new { ProductId = 1 }, new { ProductId = 2 }]
    };

    public static SqlTestDbData ProjectionWithAttribute { get; } = new()
    {
        Columns = ["Name"],
        RowCount = 2,
        Data = [new { Name = "Keyboard" }, new { Name = "Mouse" }]
    };
}

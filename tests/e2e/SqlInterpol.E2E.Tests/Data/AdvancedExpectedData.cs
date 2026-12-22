using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class AdvancedExpectedData
{
    public static SqlTestDbData DynamicStatsPage { get; } = new()
    {
        Columns = ["OrderId", "TotalAmount"],
        RowCount = 0
    };

    public static SqlTestDbData MassiveStatsPage { get; } = new()
    {
        Columns = ["OrderId", "ProductName", "TotalAmount"],
        RowCount = 0
    };

    public static SqlTestDbData ComplexRawEmptyPage { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 0
    };
}

using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class JoinSubqueryExpectedData
{
    public static SqlTestDbData WithTypeSafeProjection { get; } = new()
    {
        Columns = ["Name", "TotalPrice"],
        RowCount = 1,
        Data = [new { Name = "EmptyCategory", TotalPrice = (decimal?)null }]
    };
}

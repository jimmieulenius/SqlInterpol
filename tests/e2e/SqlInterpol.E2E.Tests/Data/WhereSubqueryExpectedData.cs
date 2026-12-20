using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class WhereSubqueryExpectedData
{
    public static SqlTestDbData WhereInSubquery { get; } = new()
    {
        Columns = ["Name"],
        RowCount = 1,
        Data = [new { Name = "ActiveHardware" }]
    };
}

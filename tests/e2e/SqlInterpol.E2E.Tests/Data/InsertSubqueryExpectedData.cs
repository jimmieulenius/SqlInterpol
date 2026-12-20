using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class InsertSubqueryExpectedData
{
    public static SqlTestDbData InsertWithSelectSubquery { get; } = new()
    {
        Columns = ["Id", "Total"],
        RowCount = 1,
        Data = [new { Id = 100, Total = 5.00m }]
    };
}

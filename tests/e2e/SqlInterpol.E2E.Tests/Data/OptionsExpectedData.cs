using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class OptionsExpectedData
{
    public static SqlTestDbData MatchedUser { get; } = new()
    {
        Columns = ["Id", "Age"],
        RowCount = 1,
        Data = [new { Id = 100, Age = 200 }]
    };

    public static SqlTestDbData EmptyPagedProducts { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 0
    };

    public static SqlTestDbData UpdatedUserStatus { get; } = new()
    {
        Columns = ["Status"],
        RowCount = 1,
        Data = [new { Status = "Active" }]
    };
}

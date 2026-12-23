using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class LexicalBoundaryExpectedData
{
    public static SqlTestDbData MatchId1 { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData MatchId2 { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 2 }]
    };

    public static SqlTestDbData MatchId3 { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 3 }]
    };

    public static SqlTestDbData AllThreeIds { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 3
    };
}

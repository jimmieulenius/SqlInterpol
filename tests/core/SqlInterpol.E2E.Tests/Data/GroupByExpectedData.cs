using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class GroupByExpectedData
{
    public static SqlTestDbData EntityExpression { get; } = new()
    {
        RowCount = 3
    };

    public static SqlTestDbData WithEnumerableCombiner { get; } = new()
    {
        RowCount = 3
    };

    public static SqlTestDbData WithSqlRaw { get; } = new()
    {
        RowCount = 2
    };

    public static SqlTestDbData MixingTypedAndRaw { get; } = new()
    {
        RowCount = 3
    };
}

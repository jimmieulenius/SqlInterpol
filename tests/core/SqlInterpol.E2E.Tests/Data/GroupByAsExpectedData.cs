using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class GroupByAsExpectedData
{
    public static SqlTestDbData WithExplicitAlias { get; } = new()
    {
        RowCount = 2
    };
}

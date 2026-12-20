using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class GroupBySubqueryExpectedData
{
    public static SqlTestDbData AgainstSubquery { get; } = new()
    {
        RowCount = 2
    };
}

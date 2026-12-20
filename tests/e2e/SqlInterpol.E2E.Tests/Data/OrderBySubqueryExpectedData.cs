using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class OrderBySubqueryExpectedData
{
    public static SqlTestDbData AgainstSubquery { get; } = new()
    {
        Columns = ["CategoryId", "MaxPrice"],
        RowCount = 3,
        Data =
        [
            new { CategoryId = 20, MaxPrice = 299.99m },
            new { CategoryId = 30, MaxPrice = 89.50m },
            new { CategoryId = 10, MaxPrice = 25.00m }
        ]
    };
}

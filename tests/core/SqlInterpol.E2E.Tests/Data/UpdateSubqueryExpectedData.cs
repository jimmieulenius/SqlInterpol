using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class UpdateSubqueryExpectedData
{
    public static SqlTestDbData UpdatedProducts { get; } = new()
    {
        Columns = ["Id", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, CategoryId = 5, Price = 99.99m },
            new { Id = 2, CategoryId = 5, Price = 0.00m },
            new { Id = 3, CategoryId = 10, Price = 40.00m }
        ]
    };
}

using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.OrderByAsTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class OrderByAsExpectedData
{
    public static SqlTestDbData WithExplicitAlias { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "IsActive", "CategoryId", "Price"],
        RowCount = 3,
        Data =
        [
            new Product { Id = 2, Name = "Adapter", IsActive = true, CategoryId = 30, Price = 14.99m },
            new Product { Id = 3, Name = "Keyboard", IsActive = true, CategoryId = 10, Price = 49.99m },
            new Product { Id = 1, Name = "Mouse", IsActive = false, CategoryId = 20, Price = 19.99m }
        ]
    };
}

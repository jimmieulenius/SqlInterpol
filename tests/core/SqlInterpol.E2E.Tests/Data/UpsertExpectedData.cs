using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class UpsertExpectedData
{
    public static SqlTestDbData CrossDialectInserted { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, PROD_NAME = "OldApple", CategoryId = 1, Price = 5.00m },
            new { Id = 42, PROD_NAME = "Apple", CategoryId = 1, Price = 10.00m }
        ]
    };

    public static SqlTestDbData ExplicitColumnsUpdated { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, PROD_NAME = "OldApple", CategoryId = 1, Price = 99.99m }
        ]
    };

    public static SqlTestDbData OnConflictDoNothingUnchanged { get; } = new()
    {
        Columns = ["Id", "PROD_NAME", "CategoryId", "Price"],
        Data =
        [
            new { Id = 1, PROD_NAME = "OldApple", CategoryId = 1, Price = 5.00m }
        ]
    };

    public static SqlTestDbData TemplateUserUpdated { get; } = new()
    {
        Columns = ["Id", "Name", "Age"],
        Data =
        [
            new { Id = 1, Name = "Charlie", Age = 32 }
        ]
    };
}

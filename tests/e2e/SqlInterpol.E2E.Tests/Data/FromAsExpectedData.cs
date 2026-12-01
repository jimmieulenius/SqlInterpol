using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.FromAsTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class FromAsExpectedData
{
    public static SqlTestDbData EntityManualAlias { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData EntitySqlTableAttribute { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData LiteralTableAsEntityWithoutAttribute { get; } = new()
    {
        Data = [new { OrderId = 100 }, new { OrderId = 101 }]
    };

    public static SqlTestDbData LiteralTableAsExplicitAliasedEntity { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData EntityAsEntityWithSchema { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData AsEntityAsItsOwnAliasInception { get; } = new()
    {
        Data =
        [
            new Product { Id = 1, Name = "Keyboard", IsActive = true, CategoryId = 10, Price = 49.99m },
            new Product { Id = 2, Name = "Mouse", IsActive = false, CategoryId = 20, Price = 19.99m }
        ]
    };

    public static SqlTestDbData EntityAutoAliasing { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData EntityAutoAliasingManualOverride { get; } = new()
    {
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData AutoAliasingInception { get; } = new()
    {
        Data =
        [
            new Product { Id = 1, Name = "Keyboard", IsActive = true, CategoryId = 10, Price = 49.99m },
            new Product { Id = 2, Name = "Mouse", IsActive = false, CategoryId = 20, Price = 19.99m }
        ]
    };
}

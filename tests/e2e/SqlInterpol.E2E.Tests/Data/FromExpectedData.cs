using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.FromTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class FromExpectedData
{
    public static SqlTestDbData SingleEntity { get; } = new()
    {
        Data =
        [
            new OrderLine(OrderId: 1, ProductItemNumber: 100, Quantity: 5, Price: 9.99m, ProductId: 200),
            new OrderLine(OrderId: 2, ProductItemNumber: 101, Quantity: 10, Price: 14.99m, ProductId: 201),
            new OrderLine(OrderId: 3, ProductItemNumber: 102, Quantity: 1, Price: 99.99m, ProductId: 202)
        ]
    };

    public static SqlTestDbData EntityWithSqlTableNameOnly { get; } = new()
    {
        Data = [new TableOnlyModel(Id: 1)]
    };

    public static SqlTestDbData EntityWithSqlTableNameAndSchema { get; } = new()
    {
        Data = [new TableAndSchemaModel(Id: 1)]
    };
}
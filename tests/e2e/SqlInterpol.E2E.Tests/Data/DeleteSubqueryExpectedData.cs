using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.DeleteSubqueryTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class DeleteSubqueryExpectedData
{
    public static SqlTestDbData DeleteWithSubquery { get; } = new()
    {
        Columns = ["OrderId", "ProductItemNumber", "Quantity", "Price", "ProductId"],
        RowCount = 1,
        Data =
        [
            new OrderLine { OrderId = 200, ProductItemNumber = 2, Quantity = 4, Price = 20.00m, ProductId = 2 }
        ]
    };
}

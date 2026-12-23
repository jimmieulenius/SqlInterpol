using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class PagingExpectedData
{
    public static SqlTestDbData WithImplicitLimitOffset { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 10,
        Data = Enumerable.Range(21, 10)
            .Select(id => (object)new { Id = id, PROD_NAME = $"Product {id:D2}" })
            .ToArray()
    };
}

using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class WhereAsExpectedData
{
    public static SqlTestDbData WithAliasedEntityAndColumn { get; } = new()
    {
        Columns = ["ProductId"],
        RowCount = 1,
        Data = [new { ProductId = 1 }]
    };
}

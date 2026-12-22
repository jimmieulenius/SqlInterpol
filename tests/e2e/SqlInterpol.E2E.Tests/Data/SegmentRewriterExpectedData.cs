using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class SegmentRewriterExpectedData
{
    public static SqlTestDbData SoftDeletedOrders { get; } = new()
    {
        Columns = ["Id", "IsDeleted"],
        RowCount = 1,
        Data =
        [
            new { Id = 42, IsDeleted = 1 },
            new { Id = 43, IsDeleted = 0 }
        ]
    };
}

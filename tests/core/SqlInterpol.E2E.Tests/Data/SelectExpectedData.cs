using SqlInterpol.Testing.Xunit;
using static SqlInterpol.Testing.Specifications.SelectTestSuite;

namespace SqlInterpol.E2E.Tests;

internal static class SelectExpectedData
{
    public static SqlTestDbData EntityExpansion { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 2,
        Data =
        [
            new ProductWithIgnoreModel { Id = 1, Name = "Keyboard", IgnoredProperty = "Ignored" },
            new ProductWithIgnoreModel { Id = 2, Name = "Mouse", IgnoredProperty = "Ignored" }
        ]
    };

    public static SqlTestDbData SingleColumn { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 2,
        Data = [new { Id = 1 }, new { Id = 2 }]
    };

    public static SqlTestDbData MultipleColumns { get; } = new()
    {
        Columns = ["Id", "CategoryId"],
        RowCount = 2,
        Data =
        [
            new { Id = 1, CategoryId = 10 },
            new { Id = 2, CategoryId = 20 }
        ]
    };

    public static SqlTestDbData SqlFunction { get; } = new()
    {
        RowCount = 1
    };

    public static SqlTestDbData LiteralParameter { get; } = new()
    {
        RowCount = 2
    };

    public static SqlTestDbData CustomColumnAttribute { get; } = new()
    {
        Columns = ["PROD_NAME"],
        RowCount = 2,
        Data =
        [
            new { PROD_NAME = "Keyboard" },
            new { PROD_NAME = "Mouse" }
        ]
    };

    public static SqlTestDbData DistinctEntityExpansionVerticalLayout { get; } = new()
    {
        Columns = ["Id", "PROD_NAME"],
        RowCount = 1,
        Data =
        [
            new ProductWithIgnoreModel { Id = 1, Name = "Keyboard", IgnoredProperty = "Ignored" }
        ]
    };

    public static SqlTestDbData LimitWithoutOffset { get; } = new()
    {
        Columns = ["Id"],
        RowCount = 1,
        Data = [new { Id = 1 }]
    };

    public static SqlTestDbData SelectPromotionOnlyProjectsScalarColumns { get; } = new()
    {
        Columns = ["Category", "Id", "Name", "Status"],
        RowCount = 2,
        Data =
        [
            new { Category = "Hardware", Id = 1, Name = "Keyboard", Status = "Active" },
            new { Category = "Accessories", Id = 2, Name = "Mouse", Status = "Inactive" }
        ]
    };
}

using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class ParameterBindingExpectedData
{
    public static SqlTestDbData TypedNullRow { get; } = new()
    {
        Columns = ["Id", "NullableCount", "Label", "Payload"],
        Data = [new { Id = 10, NullableCount = (long?)null, Label = (string?)null, Payload = (byte[]?)null }]
    };

    public static SqlTestDbData ExplicitMetadataRow { get; } = new()
    {
        Columns = ["Id", "Label", "Amount"],
        Data = [new { Id = 11, Label = "SKU-01", Amount = 12.34m }]
    };

    public static SqlTestDbData EnumIntegerRow { get; } = new()
    {
        Columns = ["Id", "FlagsInt", "NullableCount"],
        Data = [new { Id = 12, FlagsInt = (long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), NullableCount = (long?)null }]
    };

    public static SqlTestDbData EnumStringRow { get; } = new()
    {
        Columns = ["Id", "FlagsText", "Label"],
        Data = [new { Id = 13, FlagsText = "Read, Admin", Label = (string?)null }]
    };

    public static SqlTestDbData CollectionFilteredRows { get; } = new()
    {
        Columns = ["Id", "Label"],
        RowCount = 2,
        Data =
        [
            new { Id = 1, Label = "Alpha" },
            new { Id = 3, Label = "Gamma" }
        ]
    };

    public static SqlTestDbData ChainedFilteredRows { get; } = new()
    {
        Columns = ["Id", "Label"],
        RowCount = 1,
        Data = [new { Id = 2, Label = "Beta" }]
    };
}

using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class NativeTranspilationExpectedData
{
    public static SqlTestDbData ActiveUsers { get; } = new()
    {
        Columns = ["Id", "FirstName", "LastName", "IsActive", "IsDeleted"],
        RowCount = 1,
        Data =
        [
            new { Id = 1, FirstName = "Jane", LastName = "Doe", IsActive = true, IsDeleted = false }
        ]
    };

    public static SqlTestDbData BoundaryRows { get; } = new()
    {
        Columns = ["CONSTRUE", "FALSEHOOD"],
        RowCount = 1,
        Data = [new { CONSTRUE = "Yes", FALSEHOOD = "No" }]
    };

    public static SqlTestDbData ConcatRows { get; } = new()
    {
        RowCount = 2
    };

    public static SqlTestDbData SingleScalarRow { get; } = new()
    {
        RowCount = 1
    };
}

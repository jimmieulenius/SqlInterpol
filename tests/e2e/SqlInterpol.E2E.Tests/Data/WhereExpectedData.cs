using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class WhereExpectedData
{
    public sealed record ProductIdRow(int Id);

    public static SqlTestDbData SimpleParameter { get; } = new()
    {
        Data = [new ProductIdRow(Id: 42)]
    };

    public static SqlTestDbData InCollection { get; } = new()
    {
        Data =
        [
            new ProductIdRow(Id: 1),
            new ProductIdRow(Id: 3),
            new ProductIdRow(Id: 5)
        ]
    };
}

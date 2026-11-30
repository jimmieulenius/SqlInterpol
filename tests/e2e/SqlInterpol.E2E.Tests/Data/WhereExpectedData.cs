using SqlInterpol.Testing.Xunit;

namespace SqlInterpol.E2E.Tests;

internal static class WhereExpectedData
{
    public static SqlTestDbData SimpleParameter { get; } = new()
    {
        Data = [new { Id = 42 }]
    };

    public static SqlTestDbData InCollection { get; } = new()
    {
        Data =
        [
            new { Id = 1 },
            new { Id = 3 },
            new { Id = 5 }
        ]
    };
}
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqLite;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public partial class SqLiteCteTestSuite : SqLiteCteTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteCteTestSuite(SqLiteFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Select_WithCte) => new(SqlScriptExecute.None, CteExpectedData.SelectWithCte),
            nameof(Select_WithCte_AutoAliased) => new(SqlScriptExecute.None, CteExpectedData.SelectWithCte),
            nameof(Select_WithRecursiveCte) => new(SqlScriptExecute.None, CteExpectedData.SelectWithRecursiveCte),
            nameof(Select_WithRawCte) => new(SqlScriptExecute.None, CteExpectedData.SelectWithRawCte),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Cte", config, testCase);
    }
}

using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Oracle;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
[Collection("Oracle E2E")]
public partial class OracleWindowFunctionTestSuite : OracleWindowFunctionTestSuiteBase
{
    private readonly OracleFixture _fixture;

    public OracleWindowFunctionTestSuite(OracleFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Select_WindowFunction_Wysiwyg) => new(SqlScriptExecute.Seed("SeedTwoProducts"), WindowFunctionExpectedData.Wysiwyg),
            nameof(Select_RawWindowFunction) => new(SqlScriptExecute.Seed("SeedSingleProduct"), WindowFunctionExpectedData.Raw),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "WindowFunction", config, testCase);
    }
}

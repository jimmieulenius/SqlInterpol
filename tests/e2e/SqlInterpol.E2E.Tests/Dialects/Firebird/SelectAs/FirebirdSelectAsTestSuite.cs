using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Firebird;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Firebird;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
[Collection("Firebird E2E")]
public partial class FirebirdSelectAsTestSuite : FirebirdSelectAsTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdSelectAsTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(SelectAs_LiteralProjection) => new(SqlScriptExecute.None, SelectAsExpectedData.LiteralProjection),
            nameof(SelectAs_RawColumnProjection) => new(SqlScriptExecute.None, SelectAsExpectedData.RawColumnProjection),
            nameof(SelectAs_ProjectionWithAttribute) => new(SqlScriptExecute.None, SelectAsExpectedData.ProjectionWithAttribute),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "SelectAs", config, testCase);
    }
}

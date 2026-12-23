using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.MySql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
[Collection("MySql E2E")]
public partial class MySqlSelectAsTestSuite : MySqlSelectAsTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlSelectAsTestSuite(MySqlFixture fixture)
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

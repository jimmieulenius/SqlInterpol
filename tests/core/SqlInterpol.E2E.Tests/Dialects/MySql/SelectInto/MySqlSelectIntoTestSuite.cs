using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.MySql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
[Collection("MySql E2E")]
public partial class MySqlSelectIntoTestSuite : MySqlSelectIntoTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlSelectIntoTestSuite(MySqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Select_IntoNewTable) => new(SqlScriptExecute.None, SelectIntoExpectedData.CopiedProducts, SqlScriptExecute.Verify(testName)),
            nameof(Select_IntoNewTable_WithParameterizedTarget) => new(SqlScriptExecute.None, SelectIntoExpectedData.CopiedProducts, SqlScriptExecute.Verify(testName)),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "SelectInto", config, testCase);
    }
}

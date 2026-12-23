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
public partial class MySqlCteTestSuite : MySqlCteTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlCteTestSuite(MySqlFixture fixture)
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

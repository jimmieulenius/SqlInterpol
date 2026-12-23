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
public partial class MySqlWhereTestSuite : MySqlWhereTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlWhereTestSuite(MySqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Where_SimpleParameter) => new(SqlScriptExecute.Seed(testName), WhereExpectedData.SimpleParameter),
            nameof(Where_InCollection) => new(SqlScriptExecute.Seed(testName), WhereExpectedData.InCollection),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Where", config, testCase);
    }
}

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
public partial class MySqlDeleteAsTestSuite : MySqlDeleteAsTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlDeleteAsTestSuite(MySqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Delete_WithExplicitAlias) => new(SqlScriptExecute.None, DeleteAsExpectedData.RemainingOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Delete_WithoutAlias_StripsAutoAlias) => new(SqlScriptExecute.None, DeleteAsExpectedData.RemainingOrders, SqlScriptExecute.Verify("VerifyOrders")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "DeleteAs", config, testCase);
    }
}

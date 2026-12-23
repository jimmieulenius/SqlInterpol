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
public partial class OracleDeleteTestSuite : OracleDeleteTestSuiteBase
{
    private readonly OracleFixture _fixture;

    public OracleDeleteTestSuite(OracleFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Delete_PureManual) => new(SqlScriptExecute.None, DeleteExpectedData.RemainingOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Delete_MultiTable_TranslatesAcrossDialects) => new(SqlScriptExecute.None, DeleteExpectedData.RemainingProducts, SqlScriptExecute.Verify("VerifyProducts")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Delete", config, testCase);
    }
}

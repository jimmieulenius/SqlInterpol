using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Firebird;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Firebird;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
[Collection("Firebird E2E")]
public partial class FirebirdUpdateTestSuite : FirebirdUpdateTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdUpdateTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Update_WithContextualDto) => new(SqlScriptExecute.None, UpdateExpectedData.UpdatedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Update_PureManual) => new(SqlScriptExecute.None, UpdateExpectedData.UpdatedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Update_WithIgnoredProperty) => new(SqlScriptExecute.None, UpdateExpectedData.UpdatedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Update_InvalidEntity) => SqlTestE2EConfig.ExpectException,
            nameof(Update_InvalidEntityProperty) => SqlTestE2EConfig.ExpectException,
            nameof(Update_MultiTable) => SqlTestE2EConfig.ExpectException,
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Update", config, testCase);
    }
}

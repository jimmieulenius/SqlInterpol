using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.PostgreSql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public partial class PostgreSqlUpdateTestSuite : PostgreSqlUpdateTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlUpdateTestSuite(PostgreSqlFixture fixture)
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
            nameof(Update_MultiTable) => new(SqlScriptExecute.None, UpdateExpectedData.MultiTableUpdatedProducts, SqlScriptExecute.Verify("VerifyProducts")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Update", config, testCase);
    }
}

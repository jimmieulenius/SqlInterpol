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
public partial class PostgreSqlTemplateTestSuite : PostgreSqlTemplateTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlTemplateTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Template_Select) => new(SqlScriptExecute.Seed("SeedForSelect"), TemplateExpectedData.OrdersForCustomer5),
            nameof(Template_BulkInsert) => new(SqlScriptExecute.None, TemplateExpectedData.BulkInsertedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Template_Update) => new(SqlScriptExecute.Seed("SeedOrders101_103"), TemplateExpectedData.BatchUpdatedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Template_Delete) => new(SqlScriptExecute.Seed("SeedOrders101_103"), TemplateExpectedData.RemainingOrdersAfterDelete, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Template_ManualInsert) => new(SqlScriptExecute.None, TemplateExpectedData.ManualInsertedOrder, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Template_ManualUpdate) => new(SqlScriptExecute.Seed("SeedOrders101_103"), TemplateExpectedData.ManualUpdatedOrders, SqlScriptExecute.Verify("VerifyOrders")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Template", config, testCase);
    }
}

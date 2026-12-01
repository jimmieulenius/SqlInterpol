using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqlServer;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqlServer;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
[Collection("SqlServer E2E")]
public partial class SqlServerFromAsTestSuite : SqlServerFromAsTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerFromAsTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(From_EntityManualAlias) => new(SqlScriptExecute.None, FromAsExpectedData.EntityManualAlias),
            nameof(From_EntitySqlTableAttribute) => new(SqlScriptExecute.None, FromAsExpectedData.EntitySqlTableAttribute),
            nameof(From_LiteralTableAsEntityWithoutAttribute) => new(SqlScriptExecute.Seed(testName), FromAsExpectedData.LiteralTableAsEntityWithoutAttribute),
            // Unquoted 'products' resolves directly to the Products table seeded in $Init.
            nameof(From_LiteralTableAsExplicitAliasedEntity) => new(SqlScriptExecute.None, FromAsExpectedData.LiteralTableAsExplicitAliasedEntity),
            nameof(From_EntityAsEntityWithSchema) => new(SqlScriptExecute.None, FromAsExpectedData.EntityAsEntityWithSchema),
            nameof(From_As_EntityAsItsOwnAlias_Inception) => new(SqlScriptExecute.None, FromAsExpectedData.AsEntityAsItsOwnAliasInception),
            nameof(From_EntityAutoAliasing) => new(SqlScriptExecute.None, FromAsExpectedData.EntityAutoAliasing),
            nameof(From_EntityAutoAliasing_ManualOverride) => new(SqlScriptExecute.None, FromAsExpectedData.EntityAutoAliasingManualOverride),
            nameof(From_AutoAliasing_Inception) => new(SqlScriptExecute.None, FromAsExpectedData.AutoAliasingInception),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "FromAs", config, testCase);
    }
}

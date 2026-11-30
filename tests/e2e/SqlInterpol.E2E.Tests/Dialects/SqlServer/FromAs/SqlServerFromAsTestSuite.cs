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
        var (seed, expectedData) = testName switch
        {
            nameof(From_EntityManualAlias) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.EntityManualAlias),
            nameof(From_EntitySqlTableAttribute) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.EntitySqlTableAttribute),
            nameof(From_LiteralTableAsEntityWithoutAttribute) => (SqlTestDbSeed.Path(testName), FromAsExpectedData.LiteralTableAsEntityWithoutAttribute),
            nameof(From_LiteralTableAsExplicitAliasedEntity) => (SqlTestDbSeed.Path(testName), FromAsExpectedData.LiteralTableAsExplicitAliasedEntity),
            nameof(From_EntityAsEntityWithSchema) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.EntityAsEntityWithSchema),
            nameof(From_As_EntityAsItsOwnAlias_Inception) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.AsEntityAsItsOwnAliasInception),
            nameof(From_EntityAutoAliasing) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.EntityAutoAliasing),
            nameof(From_EntityAutoAliasing_ManualOverride) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.EntityAutoAliasingManualOverride),
            nameof(From_AutoAliasing_Inception) => (SqlTestDbSeed.Inline(string.Empty), FromAsExpectedData.AutoAliasingInception),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "FromAs", seed);
        testCase.ExpectedData = expectedData;
    }
}

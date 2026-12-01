using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.PostgreSql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public partial class PostgreSqlFromAsTestSuite : PostgreSqlFromAsTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlFromAsTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        var (seed, expectedData) = testName switch
        {
            nameof(From_EntityManualAlias) => (SqlTestDbSeed.None, FromAsExpectedData.EntityManualAlias),
            nameof(From_EntitySqlTableAttribute) => (SqlTestDbSeed.None, FromAsExpectedData.EntitySqlTableAttribute),
            nameof(From_LiteralTableAsEntityWithoutAttribute) => (SqlTestDbSeed.Path(testName), FromAsExpectedData.LiteralTableAsEntityWithoutAttribute),
            nameof(From_LiteralTableAsExplicitAliasedEntity) => (SqlTestDbSeed.Path(testName), FromAsExpectedData.LiteralTableAsExplicitAliasedEntity),
            nameof(From_EntityAsEntityWithSchema) => (SqlTestDbSeed.None, FromAsExpectedData.EntityAsEntityWithSchema),
            nameof(From_As_EntityAsItsOwnAlias_Inception) => (SqlTestDbSeed.None, FromAsExpectedData.AsEntityAsItsOwnAliasInception),
            nameof(From_EntityAutoAliasing) => (SqlTestDbSeed.None, FromAsExpectedData.EntityAutoAliasing),
            nameof(From_EntityAutoAliasing_ManualOverride) => (SqlTestDbSeed.None, FromAsExpectedData.EntityAutoAliasingManualOverride),
            nameof(From_AutoAliasing_Inception) => (SqlTestDbSeed.None, FromAsExpectedData.AutoAliasingInception),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "FromAs", seed);
        testCase.ExpectedData = expectedData;
    }
}

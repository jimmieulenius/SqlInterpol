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
            nameof(From_EntityManualAlias) => (SqlTestDbSeed.None, FromAsExpectedData.EntityManualAlias),
            nameof(From_EntitySqlTableAttribute) => (SqlTestDbSeed.None, FromAsExpectedData.EntitySqlTableAttribute),
            nameof(From_LiteralTableAsEntityWithoutAttribute) => (SqlTestDbSeed.Path(testName), FromAsExpectedData.LiteralTableAsEntityWithoutAttribute),
            // Unquoted 'products' resolves directly to the Products table seeded in $Init.
            nameof(From_LiteralTableAsExplicitAliasedEntity) => (SqlTestDbSeed.None, FromAsExpectedData.LiteralTableAsExplicitAliasedEntity),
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

using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Oracle;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
[Collection("Oracle E2E")]
public partial class OracleFromTestSuite : OracleFromTestSuiteBase
{
    private readonly OracleFixture _fixture;

    public OracleFromTestSuite(OracleFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        var (seed, expectedData) = testName switch
        {
            nameof(From_SingleEntity) => (SqlTestDbSeed.Path(testName), FromExpectedData.SingleEntity),
            nameof(From_Entity_WithSqlTableNameOnly) => (SqlTestDbSeed.Path(testName), FromExpectedData.EntityWithSqlTableNameOnly),
            nameof(From_Entity_WithSqlTableNameAndSchema) => (SqlTestDbSeed.Path(testName), FromExpectedData.EntityWithSqlTableNameAndSchema),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "From", seed);
        testCase.ExpectedData = expectedData;
    }
}
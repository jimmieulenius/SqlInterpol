using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.PostgreSql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public partial class PostgreSqlWhereTestSuite : PostgreSqlWhereTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlWhereTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        var (seed, expectedData) = testName switch
        {
            nameof(Where_SimpleParameter) => (SqlTestDbSeed.Path(testName), WhereExpectedData.SimpleParameter),
            nameof(Where_InCollection) => (SqlTestDbSeed.Path(testName), WhereExpectedData.InCollection),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Where", seed);
        testCase.ExpectedData = expectedData;
    }
}

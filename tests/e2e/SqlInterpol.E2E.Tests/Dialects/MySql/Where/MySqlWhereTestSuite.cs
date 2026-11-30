using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.MySql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
[Collection("MySql E2E")]
public partial class MySqlWhereTestSuite : MySqlWhereTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlWhereTestSuite(MySqlFixture fixture)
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

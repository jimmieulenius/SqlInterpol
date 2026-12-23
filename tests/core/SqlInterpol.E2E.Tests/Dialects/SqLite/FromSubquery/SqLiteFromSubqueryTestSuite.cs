using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqLite;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public partial class SqLiteFromSubqueryTestSuite : SqLiteFromSubqueryTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteFromSubqueryTestSuite(SqLiteFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(From_Subquery) => new(SqlScriptExecute.None, FromSubqueryExpectedData.FromSubquery),
            nameof(From_Subquery_AutoAliasing) => new(SqlScriptExecute.None, FromSubqueryExpectedData.FromSubquery),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "FromSubquery", config, testCase);
    }
}

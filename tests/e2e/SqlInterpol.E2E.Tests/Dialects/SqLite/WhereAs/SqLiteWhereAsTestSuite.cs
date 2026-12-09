using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqLite;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public partial class SqLiteWhereAsTestSuite : SqLiteWhereAsTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteWhereAsTestSuite(SqLiteFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Where_WithAliasedEntityAndColumn) => new(SqlScriptExecute.None, WhereAsExpectedData.WithAliasedEntityAndColumn),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "WhereAs", config, testCase);
    }
}

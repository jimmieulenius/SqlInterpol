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
public partial class SqLiteJoinAsTestSuite : SqLiteJoinAsTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteJoinAsTestSuite(SqLiteFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Join_WithLiteralAliases) => new(SqlScriptExecute.None, JoinAsExpectedData.WithLiteralAliases),
            nameof(Join_WithExplicitApiAliases) => new(SqlScriptExecute.Seed(testName), JoinAsExpectedData.WithExplicitApiAliases),
            nameof(Join_SelfJoin) => new(SqlScriptExecute.None, JoinAsExpectedData.SelfJoin),
            nameof(Join_WithSqlEntityConfig) => new(SqlScriptExecute.Seed(testName), JoinAsExpectedData.WithSqlEntityConfig),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "JoinAs", config, testCase);
    }
}

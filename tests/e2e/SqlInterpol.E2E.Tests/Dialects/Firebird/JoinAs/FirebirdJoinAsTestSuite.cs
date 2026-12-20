using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Firebird;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Firebird;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
[Collection("Firebird E2E")]
public partial class FirebirdJoinAsTestSuite : FirebirdJoinAsTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdJoinAsTestSuite(FirebirdFixture fixture)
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

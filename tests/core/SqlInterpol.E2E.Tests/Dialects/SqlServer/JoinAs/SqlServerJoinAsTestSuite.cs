using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqlServer;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqlServer;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
[Collection("SqlServer E2E")]
public partial class SqlServerJoinAsTestSuite : SqlServerJoinAsTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerJoinAsTestSuite(SqlServerFixture fixture)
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

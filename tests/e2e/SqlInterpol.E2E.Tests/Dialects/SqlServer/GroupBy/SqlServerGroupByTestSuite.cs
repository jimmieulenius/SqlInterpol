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
public partial class SqlServerGroupByTestSuite : SqlServerGroupByTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerGroupByTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(GroupBy_EntityExpression) => new(SqlScriptExecute.None, GroupByExpectedData.EntityExpression),
            nameof(GroupBy_WithEnumerableCombiner) => new(SqlScriptExecute.None, GroupByExpectedData.WithEnumerableCombiner),
            nameof(GroupBy_WithSqlRaw) => new(SqlScriptExecute.None, GroupByExpectedData.WithSqlRaw),
            nameof(GroupBy_MixingTypedAndRaw) => new(SqlScriptExecute.None, GroupByExpectedData.MixingTypedAndRaw),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "GroupBy", config, testCase);
    }
}

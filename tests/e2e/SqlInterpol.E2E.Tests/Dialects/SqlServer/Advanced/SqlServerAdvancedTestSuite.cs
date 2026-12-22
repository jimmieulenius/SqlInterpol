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
public partial class SqlServerAdvancedTestSuite : SqlServerAdvancedTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerAdvancedTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(DynamicQuery) => new(SqlScriptExecute.None, AdvancedExpectedData.DynamicStatsPage),
            nameof(AdvancedDynamicQuery) => new(SqlScriptExecute.None, AdvancedExpectedData.MassiveStatsPage),
            nameof(RawSql_ComplexStatements_PassThroughUnmodified) => new(SqlScriptExecute.None, AdvancedExpectedData.ComplexRawEmptyPage),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Advanced", config, testCase);
    }
}

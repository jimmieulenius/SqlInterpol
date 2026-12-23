using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.PostgreSql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public partial class PostgreSqlAdvancedTestSuite : PostgreSqlAdvancedTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlAdvancedTestSuite(PostgreSqlFixture fixture)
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

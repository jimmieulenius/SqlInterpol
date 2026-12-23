using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.PostgreSql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.PostgreSql;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public partial class PostgreSqlSelectTestSuite : PostgreSqlSelectTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlSelectTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Select_EntityExpansion) => new(SqlScriptExecute.None, SelectExpectedData.EntityExpansion),
            nameof(Select_SingleColumn) => new(SqlScriptExecute.None, SelectExpectedData.SingleColumn),
            nameof(Select_MultipleColumns) => new(SqlScriptExecute.None, SelectExpectedData.MultipleColumns),
            nameof(Select_SqlFunction) => new(SqlScriptExecute.None, SelectExpectedData.SqlFunction),
            nameof(Select_LiteralParameter) => new(SqlScriptExecute.None, SelectExpectedData.LiteralParameter),
            nameof(Select_CustomColumnAttribute) => new(SqlScriptExecute.None, SelectExpectedData.CustomColumnAttribute),
            nameof(Select_Distinct_EntityExpansion_VerticalLayout) => new(SqlScriptExecute.Seed(testName), SelectExpectedData.DistinctEntityExpansionVerticalLayout),
            nameof(Select_LimitWithoutOffset) => new(SqlScriptExecute.None, SelectExpectedData.LimitWithoutOffset),
            nameof(SelectPromotion_OnlyProjectsScalarColumns) => new(SqlScriptExecute.None, SelectExpectedData.SelectPromotionOnlyProjectsScalarColumns),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Select", config, testCase);
    }
}

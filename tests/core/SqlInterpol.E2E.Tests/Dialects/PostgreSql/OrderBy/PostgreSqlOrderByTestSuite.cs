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
public partial class PostgreSqlOrderByTestSuite : PostgreSqlOrderByTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlOrderByTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(OrderBy_EntityExpression) => new(SqlScriptExecute.None, OrderByExpectedData.EntityExpression),
            nameof(OrderBy_WithParamsCombiner) => new(SqlScriptExecute.Seed("OrderBy_TieBreakTotal"), OrderByExpectedData.WithCombiner),
            nameof(OrderBy_WithEnumerableCombiner) => new(SqlScriptExecute.Seed("OrderBy_TieBreakTotal"), OrderByExpectedData.WithCombiner),
            nameof(OrderBy_WithSqlRaw) => new(SqlScriptExecute.None, OrderByExpectedData.WithSqlRaw),
            nameof(OrderBy_MixingTypedAndRaw) => new(SqlScriptExecute.Seed("OrderBy_TieBreakCreatedAt"), OrderByExpectedData.MixingTypedAndRaw),
            nameof(OrderBy_ValidationRules) => SqlTestE2EConfig.ExpectException,
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "OrderBy", config, testCase);
    }
}

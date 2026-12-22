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
public partial class PostgreSqlFormattingTestSuite : PostgreSqlFormattingTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlFormattingTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Select_WithNewLines) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdAndName),
            nameof(Select_WithTabs) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdAndName),
            nameof(Select_WithExtraSpaces) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdOnly),
            nameof(Select_WithMixedWhitespace) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdOnly),
            nameof(Select_WithComments) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdOnly),
            nameof(Insert_VerticalLayout) => new(SqlScriptExecute.None, FormattingExpectedData.InsertedOrder, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Update_VerticalLayout) => new(SqlScriptExecute.Seed("SeedSingleOrder"), FormattingExpectedData.UpdatedOrder, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(BulkInsert_VerticalLayout) => new(SqlScriptExecute.None, FormattingExpectedData.BulkInsertedProducts, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(WhereIn_VerticalLayout) => new(SqlScriptExecute.Seed("SeedTwoOrders"), FormattingExpectedData.FilteredOrders),
            nameof(OrderBy_EnumerableCombiner_VerticalLayout) => new(SqlScriptExecute.Seed("SeedTwoOrders"), FormattingExpectedData.OrderedOrders),
            nameof(Select_EntityExpansion_VerticalLayout) => new(SqlScriptExecute.Seed("SeedSingleProduct"), FormattingExpectedData.ProductIdAndName),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Formatting", config, testCase);
    }
}

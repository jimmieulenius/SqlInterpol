using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqlServer;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqlServer;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
[Collection("SqlServer E2E")]
public partial class SqlServerInsertTestSuite : SqlServerInsertTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerInsertTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Insert_WithImplicitSyntax) => new(SqlScriptExecute.None, InsertExpectedData.SingleProduct, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Insert_WithExplicitValuesKeyword) => new(SqlScriptExecute.None, InsertExpectedData.SingleProduct, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Insert_PureManual) => new(SqlScriptExecute.None, InsertExpectedData.ManualOrder, SqlScriptExecute.Verify("VerifyOrders")),
            nameof(Insert_BulkImplicitSyntax) => new(SqlScriptExecute.None, InsertExpectedData.BulkProducts, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Insert_ReturningSingleColumn) => new(SqlScriptExecute.None, InsertExpectedData.ReturningSingle),
            nameof(Insert_ReturningMultipleColumns) => new(SqlScriptExecute.None, InsertExpectedData.ReturningMultiple),
            nameof(Insert_WithIgnoredProperty) => new(SqlScriptExecute.Seed(nameof(Insert_WithIgnoredProperty)), InsertExpectedData.IgnoredPropertyProduct, SqlScriptExecute.Verify("VerifyProductsIgnored")),
            nameof(Insert_RespectsEnumFormats_AndIgnoresComplexTypes) => new(SqlScriptExecute.None, InsertExpectedData.ComplexProductRow, SqlScriptExecute.Verify("VerifyComplexProducts")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Insert", config, testCase);
    }
}

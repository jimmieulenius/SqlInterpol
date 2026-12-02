using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.MySql;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.MySql;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
[Collection("MySql E2E")]
public partial class MySqlInsertTestSuite : MySqlInsertTestSuiteBase
{
    private readonly MySqlFixture _fixture;

    public MySqlInsertTestSuite(MySqlFixture fixture)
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
            nameof(Insert_ReturningSingleColumn) => SqlTestE2EConfig.Skip("MySQL dialect throws SqlDialectException for RETURNING at build time."),
            nameof(Insert_ReturningMultipleColumns) => SqlTestE2EConfig.Skip("MySQL dialect throws SqlDialectException for RETURNING at build time."),
            nameof(Insert_WithIgnoredProperty) => new(SqlScriptExecute.None, InsertExpectedData.IgnoredPropertyProduct, SqlScriptExecute.Verify("VerifyProductsIgnored")),
            nameof(Insert_RespectsEnumFormats_AndIgnoresComplexTypes) => new(SqlScriptExecute.None, InsertExpectedData.ComplexProductRow, SqlScriptExecute.Verify("VerifyComplexProducts")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Insert", config, testCase);
    }
}

using SqlInterpol.Configuration;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Oracle;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
[Collection("Oracle E2E")]
public partial class OracleInsertTestSuite : OracleInsertTestSuiteBase
{
    private readonly OracleFixture _fixture;

    public OracleInsertTestSuite(OracleFixture fixture)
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
            nameof(Insert_ReturningSingleColumn) => SqlTestE2EConfig.Skip("TODO: Oracle SQL requires RETURNING ... INTO bind variables (ORA-00925)."),
            nameof(Insert_ReturningMultipleColumns) => SqlTestE2EConfig.Skip("TODO: Oracle SQL requires RETURNING ... INTO bind variables (ORA-00925)."),
            nameof(Insert_WithIgnoredProperty) => new(SqlScriptExecute.None, InsertExpectedData.IgnoredPropertyProduct, SqlScriptExecute.Verify("VerifyProductsIgnored")),
            nameof(Insert_RespectsEnumFormats_AndIgnoresComplexTypes) => SqlTestE2EConfig.Skip("TODO: ODP.NET rejects trailing semicolons on single non-PL/SQL DML statements (ORA-00911)."),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Insert", config, testCase);
    }
}

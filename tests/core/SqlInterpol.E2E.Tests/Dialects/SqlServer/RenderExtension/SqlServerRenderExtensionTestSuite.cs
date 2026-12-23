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
public partial class SqlServerRenderExtensionTestSuite : SqlServerRenderExtensionTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerRenderExtensionTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(RenderExtension_AsDeclaration) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductRows),
            nameof(RenderExtension_AsAlias) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductRows),
                        nameof(RenderExtension_AsBase) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductRows),
            nameof(RenderExtension_AsBase_AliasOverride) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductRows),
            nameof(RenderExtension_DdlDropTable_AutoBaseName) => new(SqlScriptExecute.None, RenderExtensionExpectedData.DroppedTableCount, SqlScriptExecute.Verify("VerifyProductsDropped")),
            nameof(RenderExtension_AsColumn) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductNames),
            nameof(RenderExtension_Combined) => new(SqlScriptExecute.None, RenderExtensionExpectedData.ProductRows),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "RenderExtension", config, testCase);
    }
}

using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Firebird;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Firebird;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
[Collection("Firebird E2E")]
public partial class FirebirdRenderExtensionTestSuite : FirebirdRenderExtensionTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdRenderExtensionTestSuite(FirebirdFixture fixture)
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

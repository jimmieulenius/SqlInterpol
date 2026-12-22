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
public partial class FirebirdOptionsTestSuite : FirebirdOptionsTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdOptionsTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Options_CustomParameterIndexStart) => new(SqlScriptExecute.Seed("SeedUsers"), OptionsExpectedData.MatchedUser),
            nameof(Options_CrossDialectTranspilation_WithCustomOptions) => new(SqlScriptExecute.Seed("SeedProducts"), OptionsExpectedData.EmptyPagedProducts),
            nameof(Options_GlobalEnumFormatting_AppliesToDtoMapping) => new(SqlScriptExecute.Seed("SeedStatusEntity"), OptionsExpectedData.UpdatedUserStatus, SqlScriptExecute.Verify("VerifyStatusEntity")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Options", config, testCase);
    }
}

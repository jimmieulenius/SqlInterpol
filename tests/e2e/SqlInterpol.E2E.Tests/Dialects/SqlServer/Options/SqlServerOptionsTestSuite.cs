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
public partial class SqlServerOptionsTestSuite : SqlServerOptionsTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerOptionsTestSuite(SqlServerFixture fixture)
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

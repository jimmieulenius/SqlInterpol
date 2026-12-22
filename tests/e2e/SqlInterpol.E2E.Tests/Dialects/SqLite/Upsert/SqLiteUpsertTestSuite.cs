using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqLite;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public partial class SqLiteUpsertTestSuite : SqLiteUpsertTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteUpsertTestSuite(SqLiteFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Upsert_CrossDialect) => new(SqlScriptExecute.None, UpsertExpectedData.CrossDialectInserted, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Upsert_ExplicitColumns) => new(SqlScriptExecute.None, UpsertExpectedData.ExplicitColumnsUpdated, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Upsert_OnConflictDoNothing) => new(SqlScriptExecute.None, UpsertExpectedData.OnConflictDoNothingUnchanged, SqlScriptExecute.Verify("VerifyProducts")),
            nameof(Upsert_Template) => new(SqlScriptExecute.None, UpsertExpectedData.TemplateUserUpdated, SqlScriptExecute.Verify("VerifyUsers")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Upsert", config, testCase);
    }
}

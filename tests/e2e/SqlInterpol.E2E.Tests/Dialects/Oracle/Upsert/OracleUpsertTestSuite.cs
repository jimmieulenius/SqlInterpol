using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.Oracle;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
[Collection("Oracle E2E")]
public partial class OracleUpsertTestSuite : OracleUpsertTestSuiteBase
{
    private readonly OracleFixture _fixture;

    public OracleUpsertTestSuite(OracleFixture fixture)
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
            nameof(Upsert_OnConflictDoNothing) => SqlTestE2EConfig.ExpectException,
            nameof(Upsert_Template) => new(SqlScriptExecute.None, UpsertExpectedData.TemplateUserUpdated, SqlScriptExecute.Verify("VerifyUsers")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "Upsert", config, testCase);
    }
}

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
public partial class PostgreSqlStoredProcedureTranspilationTestSuite : PostgreSqlStoredProcedureTranspilationTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlStoredProcedureTranspilationTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
                        nameof(StoredProcedure_Call) => new(SqlScriptExecute.None, StoredProcedureTranspilationExpectedData.LoggedOrder, SqlScriptExecute.Verify("VerifyProcLog")),
            nameof(StoredProcedure_Call_Output) => new(SqlScriptExecute.None, StoredProcedureTranspilationExpectedData.OrderSummaryOutputs),
            nameof(StoredProcedure_Call_InputOutput) => new(SqlScriptExecute.None, StoredProcedureTranspilationExpectedData.DiscountedOrder, SqlScriptExecute.Verify("VerifyProcLog")),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "StoredProcedureTranspilation", config, testCase);
    }
}

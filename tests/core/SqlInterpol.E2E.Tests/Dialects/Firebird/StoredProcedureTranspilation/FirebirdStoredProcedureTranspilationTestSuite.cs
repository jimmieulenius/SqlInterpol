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
public partial class FirebirdStoredProcedureTranspilationTestSuite : FirebirdStoredProcedureTranspilationTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdStoredProcedureTranspilationTestSuite(FirebirdFixture fixture)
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
            nameof(StoredProcedure_Call_InputOutput) => SqlTestE2EConfig.ExpectException,
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "StoredProcedureTranspilation", config, testCase);
    }
}

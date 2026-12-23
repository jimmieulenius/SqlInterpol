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
public partial class SqlServerNativeTranspilationTestSuite : SqlServerNativeTranspilationTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerNativeTranspilationTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Boolean_Keywords_Transpile_To_Numeric_Where_Required) => new(SqlScriptExecute.None, NativeTranspilationExpectedData.ActiveUsers),
            nameof(Boolean_Keywords_Respect_Word_Boundaries) => new(SqlScriptExecute.None, NativeTranspilationExpectedData.BoundaryRows),
            nameof(Concat_Operator_Transpiles_To_Plus_Where_Required) => new(SqlScriptExecute.None, NativeTranspilationExpectedData.ConcatRows),
            nameof(Transpilation_Ignores_Keywords_Inside_String_Literals) => new(SqlScriptExecute.None, NativeTranspilationExpectedData.SingleScalarRow),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "NativeTranspilation", config, testCase);
    }
}

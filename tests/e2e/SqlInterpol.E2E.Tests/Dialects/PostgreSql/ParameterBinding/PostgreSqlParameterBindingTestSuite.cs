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
public partial class PostgreSqlParameterBindingTestSuite : PostgreSqlParameterBindingTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlParameterBindingTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(ParameterBinding_TypedNulls) => new(SqlScriptExecute.None, ParameterBindingExpectedData.TypedNullRow, SqlScriptExecute.Verify("VerifyProbe10")),
            nameof(ParameterBinding_ExplicitInputMetadata) => new(SqlScriptExecute.None, ParameterBindingExpectedData.ExplicitMetadataRow, SqlScriptExecute.Verify("VerifyProbe11")),
            nameof(ParameterBinding_EnumIntegerFormat) => new(SqlScriptExecute.None, ParameterBindingExpectedData.EnumIntegerRow, SqlScriptExecute.Verify("VerifyProbe12")),
            nameof(ParameterBinding_EnumStringFormat) => new(SqlScriptExecute.None, ParameterBindingExpectedData.EnumStringRow, SqlScriptExecute.Verify("VerifyProbe13")),
            nameof(ParameterBinding_ScalarCollectionsAndEnums) => new(SqlScriptExecute.None, ParameterBindingExpectedData.CollectionFilteredRows),
            nameof(ParameterBinding_ChainedAppendSequencing) => new(SqlScriptExecute.None, ParameterBindingExpectedData.ChainedFilteredRows),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "ParameterBinding", config, testCase);
    }
}

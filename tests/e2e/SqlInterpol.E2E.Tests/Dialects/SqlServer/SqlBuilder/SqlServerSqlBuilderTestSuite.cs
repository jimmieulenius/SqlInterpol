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
public partial class SqlServerSqlBuilderTestSuite : SqlServerSqlBuilderTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerSqlBuilderTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(SqlBuilder_Append) => new(SqlScriptExecute.None, SqlBuilderExpectedData.ProductId),
            nameof(SqlBuilder_AppendLine) => new(SqlScriptExecute.None, SqlBuilderExpectedData.ProductId),
            nameof(SqlBuilder_RawString) => new(SqlScriptExecute.None, SqlBuilderExpectedData.ProductId),
            nameof(SqlBuilder_Renders_Fluent_Mapped_Names) => new(SqlScriptExecute.None, SqlBuilderExpectedData.FluentOrder),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "SqlBuilder", config, testCase);
    }
}

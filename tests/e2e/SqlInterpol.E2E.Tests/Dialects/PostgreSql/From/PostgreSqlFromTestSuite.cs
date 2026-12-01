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
public partial class PostgreSqlFromTestSuite : PostgreSqlFromTestSuiteBase
{
    private readonly PostgreSqlFixture _fixture;

    public PostgreSqlFromTestSuite(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(From_SingleEntity) => new(SqlScriptExecute.Seed(testName), FromExpectedData.SingleEntity),
            nameof(From_Entity_WithSqlTableNameOnly) => new(SqlScriptExecute.Seed(testName), FromExpectedData.EntityWithSqlTableNameOnly),
            nameof(From_Entity_WithSqlTableNameAndSchema) => new(SqlScriptExecute.Seed(testName), FromExpectedData.EntityWithSqlTableNameAndSchema),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "From", config, testCase);
    }
}
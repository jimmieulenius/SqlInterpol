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
public partial class FirebirdFromTestSuite : FirebirdFromTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdFromTestSuite(FirebirdFixture fixture)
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

            // Firebird has no SQL schema support and SqlInterpol omits schema qualifiers for Firebird;
            // reuse From_Entity_WithSqlTableNameOnly to verify the flat-table query executes cleanly.
            nameof(From_Entity_WithSqlTableNameAndSchema) => new(SqlScriptExecute.Seed(nameof(From_Entity_WithSqlTableNameOnly)),
                FromExpectedData.EntityWithSqlTableNameAndSchema
            ),

            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "From", config, testCase);
    }
}
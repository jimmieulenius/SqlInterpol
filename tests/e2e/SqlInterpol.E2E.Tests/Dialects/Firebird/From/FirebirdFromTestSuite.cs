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
        var (seed, expectedData) = testName switch
        {
            nameof(From_SingleEntity) => (SqlTestDbSeed.Path(testName), FromExpectedData.SingleEntity),
            nameof(From_Entity_WithSqlTableNameOnly) => (SqlTestDbSeed.Path(testName), FromExpectedData.EntityWithSqlTableNameOnly),

            // Firebird has no SQL schema support and SqlInterpol omits schema qualifiers for Firebird;
            // reuse From_Entity_WithSqlTableNameOnly to verify the flat-table query executes cleanly.
            nameof(From_Entity_WithSqlTableNameAndSchema) => (
                SqlTestDbSeed.Path(nameof(From_Entity_WithSqlTableNameOnly)),
                FromExpectedData.EntityWithSqlTableNameAndSchema
            ),

            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "From", seed);
        testCase.ExpectedData = expectedData;
    }
}
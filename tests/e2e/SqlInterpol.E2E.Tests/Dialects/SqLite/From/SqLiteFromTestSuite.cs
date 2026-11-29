using SqlInterpol.Configuration;
using SqlInterpol.Testing.Xunit;
using SqlInterpol.Tests.Dialects.SqLite;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite.From;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public sealed class SqLiteFromTestSuite : SqLiteFromTestSuiteBase
{
    private readonly SqLiteFixture _fixture;

    public SqLiteFromTestSuite(SqLiteFixture fixture)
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

            // SqLite has no SQL schema support and SqlInterpol omits schema qualifiers for SqLite;
            // reuse From_Entity_WithSqlTableNameOnly to verify the flat-table query executes cleanly.
            nameof(From_Entity_WithSqlTableNameAndSchema) => (SqlTestDbSeed.Path(testName), FromExpectedData.EntityWithSqlTableNameOnly),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "From", seed);
        testCase.ExpectedData = expectedData;
    }
}
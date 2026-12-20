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
public partial class FirebirdGroupByTestSuite : FirebirdGroupByTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdGroupByTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(GroupBy_EntityExpression) => new(SqlScriptExecute.None, GroupByExpectedData.EntityExpression),
            nameof(GroupBy_WithEnumerableCombiner) => new(SqlScriptExecute.None, GroupByExpectedData.WithEnumerableCombiner),
            nameof(GroupBy_WithSqlRaw) => new(SqlScriptExecute.None, GroupByExpectedData.WithSqlRaw),
            nameof(GroupBy_MixingTypedAndRaw) => new(SqlScriptExecute.None, GroupByExpectedData.MixingTypedAndRaw),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "GroupBy", config, testCase);
    }
}

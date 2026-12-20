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
public partial class FirebirdSetOperationTestSuite : FirebirdSetOperationTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdSetOperationTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Intersect) => SqlTestE2EConfig.ExpectException,
            nameof(Intersect_Query) => SqlTestE2EConfig.ExpectException,
            nameof(Except) => SqlTestE2EConfig.ExpectException,
            nameof(Except_Query) => SqlTestE2EConfig.ExpectException,
            nameof(Select_UnionAll) => new(SqlScriptExecute.None, SetOperationExpectedData.SelectUnionAll),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "SetOperation", config, testCase);
    }
}

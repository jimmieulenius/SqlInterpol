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
public partial class SqlServerSetOperationTestSuite : SqlServerSetOperationTestSuiteBase
{
    private readonly SqlServerFixture _fixture;

    public SqlServerSetOperationTestSuite(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(Intersect) => new(SqlScriptExecute.None, SetOperationExpectedData.Intersect),
            nameof(Intersect_Query) => new(SqlScriptExecute.None, SetOperationExpectedData.Intersect),
            nameof(Except) => new(SqlScriptExecute.None, SetOperationExpectedData.Except),
            nameof(Except_Query) => new(SqlScriptExecute.None, SetOperationExpectedData.Except),
            nameof(Select_UnionAll) => new(SqlScriptExecute.None, SetOperationExpectedData.SelectUnionAll),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "SetOperation", config, testCase);
    }
}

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
public partial class FirebirdLexicalBoundaryTestSuite : FirebirdLexicalBoundaryTestSuiteBase
{
    private readonly FirebirdFixture _fixture;

    public FirebirdLexicalBoundaryTestSuite(FirebirdFixture fixture)
    {
        _fixture = fixture;
    }

    public override SqlBuilder CreateBuilder(SqlInterpolOptions? options = null)
        => _fixture.CreateBuilder(options);

    protected override void ConfigureE2E(SqlTestCase testCase, string testName)
    {
        SqlTestE2EConfig config = testName switch
        {
            nameof(StringHandling_EscapedQuotesInSqlLiteral) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.MatchId1),
            nameof(StringHandling_ParameterizedQuotes) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.MatchId1),
            nameof(StringHandling_MultiLineCommentWithQuotes) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.AllThreeIds),
            nameof(StringHandling_SingleLineCommentWithQuotes) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.AllThreeIds),
            nameof(StringHandling_StringLiteralWithCommentTokens) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.MatchId2),
            nameof(StringHandling_KeywordsInsideLiteral_AreIgnored) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.MatchId3),
            nameof(StringHandling_KeywordsInsideComment_AreIgnored) => new(SqlScriptExecute.None, LexicalBoundaryExpectedData.AllThreeIds),
            _ => _fixture.Unmapped(testName)
        };

        _fixture.PrepareTest(suiteFolder: "LexicalBoundary", config, testCase);
    }
}

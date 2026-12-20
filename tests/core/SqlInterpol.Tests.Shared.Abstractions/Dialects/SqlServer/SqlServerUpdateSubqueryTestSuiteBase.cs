using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqlServer;

public abstract partial class SqlServerUpdateSubqueryTestSuiteBase : IUpdateSubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqlServer(options);

    public static TheoryData<SqlTestCase> UpdateSubqueryData => [new SqlTestCase(
        expectedSql: [
            """
            WITH [stats] AS (
                SELECT [CategoryId], [Price] FROM [dbo].[Products] WHERE [Price] > 0
            )
            UPDATE [stats]
            SET [Price] = @p0
            WHERE [stats].[CategoryId] = 5
            """
        ],
        expectedParameters: [99.99m]
    )];

    public static TheoryData<SqlTestCase> UpdateTypeSafeSubqueryData => [new SqlTestCase(
        expectedSql: [
            """
            WITH [stats] AS (
                SELECT
                    [p].[CategoryId] AS [CategoryId],
                    [p].[Price] AS [Price]
                FROM [dbo].[Products] AS [p]
                WHERE [p].[Price] > 0
            )
            UPDATE [stats]
            SET [Price] = @p0
            WHERE [stats].[CategoryId] = 5
            """
        ],
        expectedParameters: [99.99m]
    )];
}

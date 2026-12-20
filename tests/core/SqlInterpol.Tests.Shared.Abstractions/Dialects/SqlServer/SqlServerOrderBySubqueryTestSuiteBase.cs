using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqlServer;

public abstract partial class SqlServerOrderBySubqueryTestSuiteBase : IOrderBySubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqlServer(options);

    public static TheoryData<SqlTestCase> OrderBySubqueryData => [new SqlTestCase([
        """
        SELECT *
        FROM
        (
            SELECT
                [p].[CategoryId] AS [CategoryId],
                MAX([p].[Price]) AS [MaxPrice]
            FROM [dbo].[Products] AS [p]
            GROUP BY [p].[CategoryId]
        ) AS [stats]
        ORDER BY [stats].[MaxPrice] DESC
        """
    ])];
}

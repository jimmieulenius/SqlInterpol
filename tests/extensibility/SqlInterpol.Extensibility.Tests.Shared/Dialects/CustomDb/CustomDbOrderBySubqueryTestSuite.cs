using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbOrderBySubqueryTestSuite : IOrderBySubqueryTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => 
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> OrderBySubqueryData => [new SqlTestCase([
        """
        SELECT *
        FROM
        (
            SELECT
                <<p>>.<<CategoryId>> AS <<CategoryId>>,
                MAX(<<p>>.<<Price>>) AS <<MaxPrice>>
            FROM <<dbo>>.<<Products>> AS <<p>>
            GROUP BY <<p>>.<<CategoryId>>
        ) AS <<stats>>
        ORDER BY <<stats>>.<<MaxPrice>> DESC
        """
    ])];
}

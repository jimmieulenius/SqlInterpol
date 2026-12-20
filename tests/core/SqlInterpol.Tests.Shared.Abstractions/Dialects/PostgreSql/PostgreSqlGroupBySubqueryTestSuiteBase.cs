using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.PostgreSql;

public abstract partial class PostgreSqlGroupBySubqueryTestSuiteBase : IGroupBySubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.PostgreSql(options);

    public static TheoryData<SqlTestCase> GroupBySubqueryData => [new SqlTestCase([
        """
        SELECT "stats"."CategoryId", COUNT(*)
        FROM (
            SELECT "p"."CategoryId" AS "CategoryId", MAX("p"."Price") AS "MaxPrice" FROM "dbo"."Products" AS "p" GROUP BY "p"."CategoryId"
        ) AS "stats"
        GROUP BY "stats"."CategoryId"
        """
    ])];
}

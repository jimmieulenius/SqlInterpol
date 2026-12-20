using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleGroupBySubqueryTestSuiteBase : IGroupBySubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> GroupBySubqueryData => [new SqlTestCase([
        """
        SELECT "stats"."CategoryId", COUNT(*)
        FROM (
            SELECT "p"."CategoryId" AS "CategoryId", MAX("p"."Price") AS "MaxPrice" FROM "dbo"."Products" "p" GROUP BY "p"."CategoryId"
        ) "stats"
        GROUP BY "stats"."CategoryId"
        """
    ])];
}

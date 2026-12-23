using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleUpdateSubqueryTestSuiteBase : IUpdateSubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> UpdateSubqueryData => [new SqlTestCase(
        expectedSql: [
            """
            UPDATE (SELECT "CategoryId", "Price" FROM "dbo"."Products" WHERE "Price" > 0) "stats"
            SET "Price" = :p0
            WHERE "stats"."CategoryId" = 5
            """
        ],
        expectedParameters: [99.99m]
    )];

    public static TheoryData<SqlTestCase> UpdateTypeSafeSubqueryData => [new SqlTestCase(
        expectedSql: [
            """
            UPDATE (SELECT "p"."CategoryId" AS "CategoryId", "p"."Price" AS "Price" FROM "dbo"."Products" "p" WHERE "p"."Price" > 0) "stats"
            SET "Price" = :p0
            WHERE "stats"."CategoryId" = 5
            """
        ],
        expectedParameters: [99.99m]
    )];
}

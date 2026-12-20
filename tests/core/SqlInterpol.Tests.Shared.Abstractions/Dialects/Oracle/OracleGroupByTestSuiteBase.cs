using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleGroupByTestSuiteBase : IGroupByTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> GroupByCombinerData => [new SqlTestCase([
        """
        SELECT "dbo"."Orders"."CategoryId", "dbo"."Orders"."order_status", COUNT(*)
        FROM "dbo"."Orders"
        GROUP BY "dbo"."Orders"."CategoryId", "dbo"."Orders"."order_status"
        """
    ])];

    public static TheoryData<SqlTestCase> GroupByWithSqlRawData => [new SqlTestCase([
        """
        SELECT UPPER("order_status"), COUNT(*)
        FROM "dbo"."Orders"
        GROUP BY UPPER("order_status")
        """
    ])];

    public static TheoryData<SqlTestCase> GroupByMixingTypedAndRawData => [new SqlTestCase([
        """
        SELECT "dbo"."Orders"."CategoryId", UPPER("order_status"), COUNT(*)
        FROM "dbo"."Orders"
        GROUP BY "dbo"."Orders"."CategoryId", UPPER("order_status")
        """
    ])];
}

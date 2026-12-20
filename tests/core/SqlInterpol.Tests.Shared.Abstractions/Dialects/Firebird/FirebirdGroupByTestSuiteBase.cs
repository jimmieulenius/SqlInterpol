using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Firebird;

public abstract partial class FirebirdGroupByTestSuiteBase : IGroupByTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Firebird(options);

    public static TheoryData<SqlTestCase> GroupByCombinerData => [new SqlTestCase([
        """
        SELECT "Orders"."CategoryId", "Orders"."order_status", COUNT(*)
        FROM "Orders"
        GROUP BY "Orders"."CategoryId", "Orders"."order_status"
        """
    ])];

    public static TheoryData<SqlTestCase> GroupByWithSqlRawData => [new SqlTestCase([
        """
        SELECT UPPER("order_status"), COUNT(*)
        FROM "Orders"
        GROUP BY UPPER("order_status")
        """
    ])];

    public static TheoryData<SqlTestCase> GroupByMixingTypedAndRawData => [new SqlTestCase([
        """
        SELECT "Orders"."CategoryId", UPPER("order_status"), COUNT(*)
        FROM "Orders"
        GROUP BY "Orders"."CategoryId", UPPER("order_status")
        """
    ])];
}

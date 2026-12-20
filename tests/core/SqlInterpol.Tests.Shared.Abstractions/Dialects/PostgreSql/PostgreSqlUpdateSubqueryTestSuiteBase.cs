using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.PostgreSql;

public abstract partial class PostgreSqlUpdateSubqueryTestSuiteBase : IUpdateSubqueryTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.PostgreSql(options);

    public static TheoryData<SqlTestCase> UpdateSubqueryData =>
        [new SqlTestCase(expectedExceptionType: typeof(SqlDialectException))];

    public static TheoryData<SqlTestCase> UpdateTypeSafeSubqueryData =>
        [new SqlTestCase(expectedExceptionType: typeof(SqlDialectException))];
}

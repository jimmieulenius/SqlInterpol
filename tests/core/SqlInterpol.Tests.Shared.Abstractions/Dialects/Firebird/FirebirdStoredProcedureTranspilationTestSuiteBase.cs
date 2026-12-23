using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Firebird;

public abstract partial class FirebirdStoredProcedureTranspilationTestSuiteBase : IStoredProcedureTranspilationTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Firebird(options);

    public static TheoryData<SqlTestCase> CallData =>
    [
        new SqlTestCase(
            expectedSql: ["EXECUTE PROCEDURE process_order(@p0, @p1)"],
            expectedParameters: [1, "Active"])
    ];

    public static TheoryData<SqlTestCase> CallOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["EXECUTE PROCEDURE get_order_summary(@p0)"],
            expectedParameters: [1, null, null])
    ];

    public static TheoryData<SqlTestCase> CallInputOutputData =>
    [
        new SqlTestCase(typeof(SqlDialectException))
    ];
}

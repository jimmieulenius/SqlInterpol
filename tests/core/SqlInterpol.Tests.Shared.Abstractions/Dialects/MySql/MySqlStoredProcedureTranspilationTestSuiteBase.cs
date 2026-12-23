using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.MySql;

public abstract partial class MySqlStoredProcedureTranspilationTestSuiteBase : IStoredProcedureTranspilationTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.MySql(options);

    public static TheoryData<SqlTestCase> CallData =>
    [
        new SqlTestCase(
            expectedSql: ["CALL process_order(@p0, @p1)"],
            expectedParameters: [1, "Active"])
    ];

    public static TheoryData<SqlTestCase> CallOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["SET @_si_p1 = NULL, @_si_p2 = NULL; CALL get_order_summary(@p0, @_si_p1, @_si_p2)"],
            expectedParameters: [1, null, null])
    ];

    public static TheoryData<SqlTestCase> CallInputOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["SET @_si_p1 = @p1; CALL apply_discount(@p0, @_si_p1)"],
            expectedParameters: [1, 100.00m])
    ];
}

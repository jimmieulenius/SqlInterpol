using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqlServer;

public abstract partial class SqlServerStoredProcedureTranspilationTestSuiteBase : IStoredProcedureTranspilationTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqlServer(options);

    public static TheoryData<SqlTestCase> CallData =>
    [
        new SqlTestCase(
            expectedSql: ["EXEC process_order @p0, @p1"],
            expectedParameters: [1, "Active"])
    ];

    public static TheoryData<SqlTestCase> CallOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["EXEC get_order_summary @p0, @p1 OUTPUT, @p2 OUTPUT"],
            expectedParameters: [1, null, null])
    ];

    public static TheoryData<SqlTestCase> CallInputOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["EXEC apply_discount @p0, @p1 OUTPUT"],
            expectedParameters: [1, 100.00m])
    ];
}

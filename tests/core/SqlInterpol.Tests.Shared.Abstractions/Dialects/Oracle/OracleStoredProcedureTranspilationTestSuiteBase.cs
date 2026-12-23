using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleStoredProcedureTranspilationTestSuiteBase : IStoredProcedureTranspilationTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> CallData =>
    [
        new SqlTestCase(
            expectedSql: ["BEGIN process_order(:p0, :p1); END;"],
            expectedParameters: [1, "Active"])
    ];

    public static TheoryData<SqlTestCase> CallOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["BEGIN get_order_summary(:p0, :p1, :p2); END;"],
            expectedParameters: [1, null, null])
    ];

    public static TheoryData<SqlTestCase> CallInputOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["BEGIN apply_discount(:p0, :p1); END;"],
            expectedParameters: [1, 100.00m])
    ];
}

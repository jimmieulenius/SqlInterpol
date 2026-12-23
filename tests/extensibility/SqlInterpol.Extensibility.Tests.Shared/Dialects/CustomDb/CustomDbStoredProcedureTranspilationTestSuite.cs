using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbStoredProcedureTranspilationTestSuite : IStoredProcedureTranspilationTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) =>
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> CallData =>
    [
        new SqlTestCase(
            expectedSql: ["CALL process_order(!!100, !!101)"],
            expectedParameters: [1, "Active"])
    ];

    public static TheoryData<SqlTestCase> CallOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["CALL get_order_summary(!!100, !!101, !!102)"],
            expectedParameters: [1, null, null])
    ];

    public static TheoryData<SqlTestCase> CallInputOutputData =>
    [
        new SqlTestCase(
            expectedSql: ["CALL apply_discount(!!100, !!101)"],
            expectedParameters: [1, 100.00m])
    ];
}

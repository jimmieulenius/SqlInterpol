using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqLite;

public abstract partial class SqLiteStoredProcedureTranspilationTestSuiteBase : IStoredProcedureTranspilationTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqLite(options);

    public static TheoryData<SqlTestCase> CallData => [new SqlTestCase(typeof(SqlDialectException))];
    public static TheoryData<SqlTestCase> CallOutputData => [new SqlTestCase(typeof(SqlDialectException))];
    public static TheoryData<SqlTestCase> CallInputOutputData => [new SqlTestCase(typeof(SqlDialectException))];
}

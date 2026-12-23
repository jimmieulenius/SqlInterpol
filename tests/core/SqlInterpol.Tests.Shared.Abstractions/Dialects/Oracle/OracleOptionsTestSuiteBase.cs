using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleOptionsTestSuiteBase : IOptionsTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> CustomParameterIndexStartData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id = :p50 AND Age = :p51"],
        expectedParameters: [100, 200]
    )];

    public static TheoryData<SqlTestCase> EnumFormattingData => [new SqlTestCase(
        expectedSql: ["UPDATE \"dbo\".\"Users\" SET \"Status\" = :p0"],
        expectedParameters: ["Active"]
    )];

    public static TheoryData<SqlTestCase> CrossDialectTranspilationWithCustomOptionsData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Products ORDER BY Id OFFSET :p1 ROWS FETCH NEXT :p0 ROWS ONLY"],
        expectedParameters: [10, 20]
    )];
}
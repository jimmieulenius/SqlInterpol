using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbSelectTestSuite : ISelectTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => 
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> SelectExpansionData => [new SqlTestCase([
        "SELECT <<p1>>.<<Id>>, <<p1>>.<<PROD_NAME>>\nFROM <<dbo>>.<<Products>> AS <<p1>>"
    ])];

    public static TheoryData<SqlTestCase> SingleColumnData => [new SqlTestCase([
        "SELECT\n    <<dbo>>.<<Products>>.<<Id>>\nFROM <<dbo>>.<<Products>>"
    ])];

    public static TheoryData<SqlTestCase> MultipleColumnsData => [new SqlTestCase([
        "SELECT\n    <<dbo>>.<<Products>>.<<Id>>,\n    <<dbo>>.<<Products>>.<<CategoryId>>\nFROM <<dbo>>.<<Products>>"
    ])];

    public static TheoryData<SqlTestCase> SqlFunctionData => [new SqlTestCase([
        "SELECT\n    COUNT(<<dbo>>.<<Products>>.<<Id>>)\nFROM <<dbo>>.<<Products>>"
    ])];

    public static TheoryData<SqlTestCase> LiteralParameterData => [new SqlTestCase([
        "SELECT\n    !!100\nFROM <<dbo>>.<<Products>>"
    ])];

    public static TheoryData<SqlTestCase> CustomColumnAttributeData => [new SqlTestCase([
        "SELECT\n    <<dbo>>.<<Products>>.<<PROD_NAME>>\nFROM <<dbo>>.<<Products>>"
    ])];

    public static TheoryData<SqlTestCase> SelectDistinctVerticalLayoutData => [new SqlTestCase([
        "SELECT DISTINCT\n    <<p1>>.<<Id>>,\n    <<p1>>.<<PROD_NAME>>\nFROM <<dbo>>.<<Products>> AS <<p1>>"
    ])];

    public static TheoryData<SqlTestCase> LimitOnlyData => [new SqlTestCase([
        "SELECT <<dbo>>.<<Products>>.<<Id>>\nFROM <<dbo>>.<<Products>>\nORDER BY <<dbo>>.<<Products>>.<<Id>>\nLIMIT 1"
    ])];

    public static TheoryData<SqlTestCase> SelectComplexData => [new SqlTestCase([
        "SELECT <<p>>.<<Category>>, <<p>>.<<Id>>, <<p>>.<<Name>>, <<p>>.<<Status>>\nFROM <<tbl_complex_products>> AS <<p>>"
    ])];
}
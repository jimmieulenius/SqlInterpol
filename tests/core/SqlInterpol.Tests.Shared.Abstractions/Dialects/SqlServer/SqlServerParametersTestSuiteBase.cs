using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqlServer;

public abstract partial class SqlServerParametersTestSuiteBase : IParametersTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqlServer(options);

    public static TheoryData<SqlTestCase> SingleParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id = @p0 AND Name = @p1"],
        expectedParameters: [42, "Test"]
    )];

    public static TheoryData<SqlTestCase> NullParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = @p0"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> CollectionParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id IN (@p0, @p1, @p2)"],
        expectedParameters: [1, 2, 3]
    )];

    public static TheoryData<SqlTestCase> ExplicitSqlArgData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = @p0"],
        expectedParameters: ["Alice"]
    )];

    public static TheoryData<SqlTestCase> ZeroParameterData => [new SqlTestCase(
        expectedSql: ["SELECT 1"]
    )];

    public static TheoryData<SqlTestCase> TypedNullParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p0, @p1, @p2"],
        expectedParameters: [null, null, null]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p0, @p1"],
        expectedParameters: [(long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p0, @p1"],
        expectedParameters: ["Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ParameterPrefixOverrideData => [new SqlTestCase(
        expectedSql: ["SELECT $arg0"],
        expectedParameters: [42]
    )];

    public static TheoryData<SqlTestCase> InputAndOutputWrappersData => [new SqlTestCase(
        expectedSql: ["EXEC CreateOrder @p0, @p1, @p2"],
        expectedParameters: ["SKU-01", null, 12.34m]
    )];

    public static TheoryData<SqlTestCase> ParameterNameCacheData => [new SqlTestCase(
        expectedSql: ["@p128"]
    )];

    public static TheoryData<SqlTestCase> OutputConversionData => [new SqlTestCase(
        expectedSql: ["SELECT @p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7"],
        expectedParameters: [null, null, null, null, null, null, null, null]
    )];

    public static TheoryData<SqlTestCase> BinderDbTypeInferenceData => [new SqlTestCase(
        expectedSql: ["SELECT @p0, @p1, @p2"],
        expectedParameters: [new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), null, null]
    )];

    public static TheoryData<string, SqlTestCase> UnsizedOutputValidationData => new()
    {
        { "decimal", new SqlTestCase(expectedExceptionType: typeof(InvalidOperationException)) },
        { "string",  new SqlTestCase(expectedExceptionType: typeof(InvalidOperationException)) },
        { "binary",  new SqlTestCase(expectedExceptionType: typeof(InvalidOperationException)) },
    };

    public static TheoryData<SqlTestCase> ReaderDeferredOutputData => [new SqlTestCase(
        expectedSql: ["SELECT @p0"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ManualReturningIntoData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'SqlServer' does not support the operation or fragment type: 'RETURNING INTO'."
    )];

    public static TheoryData<SqlTestCase> MultiRowInsertReturningData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO [dbo].[Products] ([PROD_NAME], [CategoryId], [Price])
            OUTPUT inserted.[Id]
            VALUES (@p0, @p1, @p2), (@p3, @p4, @p5)
            """],
        expectedParameters: ["Prod1", 1, 10m, "Prod2", 2, 20m]
    )];

    public static TheoryData<SqlTestCase> SynthesizedReturningReaderData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO [dbo].[Products] ([PROD_NAME], [CategoryId], [Price])
            OUTPUT inserted.[Id], inserted.[PROD_NAME]
            VALUES (@p0, @p1, @p2)
            """],
        expectedParameters: ["Widget", 5, 14.50m]
    )];

    public static TheoryData<SqlTestCase> ChainedAppendParametersData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Active = @p0 AND Id IN (@p1, @p2) AND Note = @p3 AND Tag = @p4 AND Count = @p5"],
        expectedParameters: [true, 10, 20, null, "VIP", null]
    )];
}

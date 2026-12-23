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
        expectedSql: ["EXEC CreateOrder @p0, @p1 OUTPUT, @p2 OUTPUT"],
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

    public static TheoryData<SqlTestCase> ReaderExplicitStrategyData => [new SqlTestCase(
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

    public static TheoryData<SqlTestCase> ScalarCollectionShapesData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users
            WHERE A0 IN () AND A1 IN (@p0) AND AB IN (@p1, @p2, @p3, @p4, @p5, @p6)
            AND NI IN (@p7, @p8, @p9) AND NS IN (@p10, @p11)
            AND L0 IN () AND L2 IN (@p12, @p13)
            AND R0 IN () AND R1 IN (@p14) AND R2 IN (@p15, @p16)
            AND IM IN (@p17, @p18) AND S0 IN () AND S1 IN (@p19)
            AND E0 IN () AND E1 IN (@p20) AND E2 IN (@p21, @p22)
            """],
        expectedParameters: [42, -2, -1, 0, 256, 257, 42, 7, null, 9, "alpha", null, 10, 20, 30, 31, 32, 40, 41, 50, 60, 61, 62]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionNullsAndBinaryData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE N1 = @p0 AND N2 = @p1 AND N3 = @p2 AND B1 = @p3 AND B2 = @p4 AND B3 IN (@p5, @p6) AND S = @p7"],
        expectedParameters: [null, null, null, ParameterProduct.SampleBinaryPayload, ParameterProduct.SampleBinaryPayload, (byte)8, (byte)9, "abc"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionVerticalLayoutData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users WHERE A IN (@p0 ;
               @p1) AND L IN (@p2 ;
               @p3) AND R IN (@p4 ;
               @p5) AND E IN (@p6 ;
               @p7)
            """],
        expectedParameters: [10, 20, 30, 40, 50, 60, 70, 80]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsIntegerData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (@p0, @p1) AND F2 IN (@p2, @p3, @p4)"],
        expectedParameters: [(long)ParameterTestFlags.Read, (long)(ParameterTestFlags.Write | ParameterTestFlags.Admin), (long)ParameterTestFlags.Read, null, (long)ParameterTestFlags.Write]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsStringData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (@p0, @p1) AND F2 IN (@p2, @p3, @p4)"],
        expectedParameters: ["Read", "Write, Admin", "Read", null, "Write"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionCacheOverflowData => [new SqlTestCase(
        expectedSql: [$"SELECT * FROM Users WHERE Id IN ({string.Join(", ", Enumerable.Range(0, 135).Select(static i => $"@p{i}"))})"],
        expectedParameters: Enumerable.Range(0, 135).Cast<object?>().ToArray()
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionParameterLimitData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlParameterLimitException)
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionAfterDeferredFragmentData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE EXISTS (SELECT Id FROM Tenants WHERE TenantId = @p0) AND Id IN (@p1, @p2) AND Status = @p3"],
        expectedParameters: [99, 10, 20, 1]
    )];
}

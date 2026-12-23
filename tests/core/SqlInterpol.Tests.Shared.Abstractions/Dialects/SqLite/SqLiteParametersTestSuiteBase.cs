using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.SqLite;

public abstract partial class SqLiteParametersTestSuiteBase : IParametersTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.SqLite(options);

    public static TheoryData<SqlTestCase> SingleParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id = @p1 AND Name = @p2"],
        expectedParameters: [42, "Test"]
    )];

    public static TheoryData<SqlTestCase> NullParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = @p1"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> CollectionParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id IN (@p1, @p2, @p3)"],
        expectedParameters: [1, 2, 3]
    )];

    public static TheoryData<SqlTestCase> ExplicitSqlArgData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = @p1"],
        expectedParameters: ["Alice"]
    )];

    public static TheoryData<SqlTestCase> ZeroParameterData => [new SqlTestCase(
        expectedSql: ["SELECT 1"]
    )];

    public static TheoryData<SqlTestCase> TypedNullParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p1, @p2, @p3"],
        expectedParameters: [null, null, null]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p1, @p2"],
        expectedParameters: [(long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringParametersData => [new SqlTestCase(
        expectedSql: ["SELECT @p1, @p2"],
        expectedParameters: ["Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ParameterPrefixOverrideData => [new SqlTestCase(
        expectedSql: ["SELECT $arg1"],
        expectedParameters: [42]
    )];

    public static TheoryData<SqlTestCase> InputAndOutputWrappersData => [new SqlTestCase(typeof(SqlDialectException))];

    public static TheoryData<SqlTestCase> ParameterNameCacheData => [new SqlTestCase(
        expectedSql: ["@p128"]
    )];

    public static TheoryData<SqlTestCase> OutputConversionData => [new SqlTestCase(
        expectedSql: ["SELECT @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8"],
        expectedParameters: [null, null, null, null, null, null, null, null]
    )];

    public static TheoryData<SqlTestCase> BinderDbTypeInferenceData => [new SqlTestCase(
        expectedSql: ["SELECT @p1, @p2, @p3"],
        expectedParameters: [new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), null, null]
    )];

    public static TheoryData<string, SqlTestCase> UnsizedOutputValidationData => new()
    {
        { "decimal", new SqlTestCase(expectedSql: ["SELECT @p1"], expectedParameters: [null]) },
        { "string",  new SqlTestCase(expectedSql: ["SELECT @p1"], expectedParameters: [null]) },
        { "binary",  new SqlTestCase(expectedSql: ["SELECT @p1"], expectedParameters: [null]) },
    };

    public static TheoryData<SqlTestCase> ReaderDeferredOutputData => [new SqlTestCase(
        expectedSql: ["SELECT @p1"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ReaderExplicitStrategyData => [new SqlTestCase(
        expectedSql: ["SELECT @p1"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ManualReturningIntoData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'SqLite' does not support the operation or fragment type: 'RETURNING INTO'."
    )];

    public static TheoryData<SqlTestCase> MultiRowInsertReturningData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (@p1, @p2, @p3), (@p4, @p5, @p6)
            RETURNING "Id"
            """],
        expectedParameters: ["Prod1", 1, 10m, "Prod2", 2, 20m]
    )];

    public static TheoryData<SqlTestCase> SynthesizedReturningReaderData => [new SqlTestCase(
        expectedSql: ["""
            INSERT INTO "Products" ("PROD_NAME", "CategoryId", "Price")
            VALUES (@p1, @p2, @p3)
            RETURNING "Id", "PROD_NAME"
            """],
        expectedParameters: ["Widget", 5, 14.50m]
    )];

    public static TheoryData<SqlTestCase> ChainedAppendParametersData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Active = @p1 AND Id IN (@p2, @p3) AND Note = @p4 AND Tag = @p5 AND Count = @p6"],
        expectedParameters: [true, 10, 20, null, "VIP", null]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionShapesData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users
            WHERE A0 IN () AND A1 IN (@p1) AND AB IN (@p2, @p3, @p4, @p5, @p6, @p7)
            AND NI IN (@p8, @p9, @p10) AND NS IN (@p11, @p12)
            AND L0 IN () AND L2 IN (@p13, @p14)
            AND R0 IN () AND R1 IN (@p15) AND R2 IN (@p16, @p17)
            AND IM IN (@p18, @p19) AND S0 IN () AND S1 IN (@p20)
            AND E0 IN () AND E1 IN (@p21) AND E2 IN (@p22, @p23)
            """],
        expectedParameters: [42, -2, -1, 0, 256, 257, 42, 7, null, 9, "alpha", null, 10, 20, 30, 31, 32, 40, 41, 50, 60, 61, 62]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionNullsAndBinaryData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE N1 = @p1 AND N2 = @p2 AND N3 = @p3 AND B1 = @p4 AND B2 = @p5 AND B3 IN (@p6, @p7) AND S = @p8"],
        expectedParameters: [null, null, null, ParameterProduct.SampleBinaryPayload, ParameterProduct.SampleBinaryPayload, (byte)8, (byte)9, "abc"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionVerticalLayoutData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users WHERE A IN (@p1 ;
               @p2) AND L IN (@p3 ;
               @p4) AND R IN (@p5 ;
               @p6) AND E IN (@p7 ;
               @p8)
            """],
        expectedParameters: [10, 20, 30, 40, 50, 60, 70, 80]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsIntegerData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (@p1, @p2) AND F2 IN (@p3, @p4, @p5)"],
        expectedParameters: [(long)ParameterTestFlags.Read, (long)(ParameterTestFlags.Write | ParameterTestFlags.Admin), (long)ParameterTestFlags.Read, null, (long)ParameterTestFlags.Write]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsStringData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (@p1, @p2) AND F2 IN (@p3, @p4, @p5)"],
        expectedParameters: ["Read", "Write, Admin", "Read", null, "Write"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionCacheOverflowData => [new SqlTestCase(
        expectedSql: [$"SELECT * FROM Users WHERE Id IN ({string.Join(", ", Enumerable.Range(1, 135).Select(static i => $"@p{i}"))})"],
        expectedParameters: Enumerable.Range(0, 135).Cast<object?>().ToArray()
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionParameterLimitData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlParameterLimitException)
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionAfterDeferredFragmentData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE EXISTS (SELECT Id FROM Tenants WHERE TenantId = @p1) AND Id IN (@p2, @p3) AND Status = @p4"],
        expectedParameters: [99, 10, 20, 1]
    )];
}

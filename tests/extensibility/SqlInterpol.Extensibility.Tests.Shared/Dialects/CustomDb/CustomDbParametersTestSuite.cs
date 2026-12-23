using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbParametersTestSuite : IParametersTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => 
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> SingleParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id = !!100 AND Name = !!101"],
        expectedParameters: [42, "Test"]
    )];

    public static TheoryData<SqlTestCase> NullParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = !!100"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> CollectionParameterData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Id IN (!!100, !!101, !!102)"],
        expectedParameters: [1, 2, 3]
    )];

    public static TheoryData<SqlTestCase> ExplicitSqlArgData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Name = !!100"],
        expectedParameters: ["Alice"]
    )];

    public static TheoryData<SqlTestCase> ZeroParameterData => [new SqlTestCase(
        expectedSql: ["SELECT 1"]
    )];

    public static TheoryData<SqlTestCase> TypedNullParametersData => [new SqlTestCase(
        expectedSql: ["SELECT !!100, !!101, !!102"],
        expectedParameters: [null, null, null]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerParametersData => [new SqlTestCase(
        expectedSql: ["SELECT !!100, !!101"],
        expectedParameters: [(long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringParametersData => [new SqlTestCase(
        expectedSql: ["SELECT !!100, !!101"],
        expectedParameters: ["Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ParameterPrefixOverrideData => [new SqlTestCase(
        expectedSql: ["SELECT $arg100"],
        expectedParameters: [42]
    )];

    public static TheoryData<SqlTestCase> InputAndOutputWrappersData => [new SqlTestCase(
        expectedSql: ["CALL CreateOrder(!!100, !!101, !!102)"],
        expectedParameters: ["SKU-01", null, 12.34m]
    )];

    public static TheoryData<SqlTestCase> ParameterNameCacheData => [new SqlTestCase(
        expectedSql: ["!!128"]
    )];

    public static TheoryData<SqlTestCase> OutputConversionData => [new SqlTestCase(
        expectedSql: ["SELECT !!100, !!101, !!102, !!103, !!104, !!105, !!106, !!107"],
        expectedParameters: [null, null, null, null, null, null, null, null]
    )];

    public static TheoryData<SqlTestCase> BinderDbTypeInferenceData => [new SqlTestCase(
        expectedSql: ["SELECT !!100, !!101, !!102"],
        expectedParameters: [new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc), null, null]
    )];

    public static TheoryData<string, SqlTestCase> UnsizedOutputValidationData => new()
    {
        { "decimal", new SqlTestCase(expectedSql: ["SELECT !!100"], expectedParameters: [null]) },
        { "string",  new SqlTestCase(expectedSql: ["SELECT !!100"], expectedParameters: [null]) },
        { "binary",  new SqlTestCase(expectedSql: ["SELECT !!100"], expectedParameters: [null]) },
    };

    public static TheoryData<SqlTestCase> ReaderDeferredOutputData => [new SqlTestCase(
        expectedSql: ["SELECT !!100"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ReaderExplicitStrategyData => [new SqlTestCase(
        expectedSql: ["SELECT !!100"],
        expectedParameters: [null]
    )];

    public static TheoryData<SqlTestCase> ManualReturningIntoData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'CustomDb' does not support the operation or fragment type: 'RETURNING'."
    )];

    public static TheoryData<SqlTestCase> MultiRowInsertReturningData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'CustomDb' does not support the operation or fragment type: 'RETURNING'."
    )];

    public static TheoryData<SqlTestCase> SynthesizedReturningReaderData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlDialectException),
        expectedExceptionMessage: "The SQL dialect 'CustomDb' does not support the operation or fragment type: 'RETURNING'."
    )];

    public static TheoryData<SqlTestCase> ChainedAppendParametersData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE Active = !!100 AND Id IN (!!101, !!102) AND Note = !!103 AND Tag = !!104 AND Count = !!105"],
        expectedParameters: [true, 10, 20, null, "VIP", null]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionShapesData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users
            WHERE A0 IN () AND A1 IN (!!100) AND AB IN (!!101, !!102, !!103, !!104, !!105, !!106)
            AND NI IN (!!107, !!108, !!109) AND NS IN (!!110, !!111)
            AND L0 IN () AND L2 IN (!!112, !!113)
            AND R0 IN () AND R1 IN (!!114) AND R2 IN (!!115, !!116)
            AND IM IN (!!117, !!118) AND S0 IN () AND S1 IN (!!119)
            AND E0 IN () AND E1 IN (!!120) AND E2 IN (!!121, !!122)
            """],
        expectedParameters: [42, -2, -1, 0, 256, 257, 42, 7, null, 9, "alpha", null, 10, 20, 30, 31, 32, 40, 41, 50, 60, 61, 62]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionNullsAndBinaryData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE N1 = !!100 AND N2 = !!101 AND N3 = !!102 AND B1 = !!103 AND B2 = !!104 AND B3 IN (!!105, !!106) AND S = !!107"],
        expectedParameters: [null, null, null, ParameterProduct.SampleBinaryPayload, ParameterProduct.SampleBinaryPayload, (byte)8, (byte)9, "abc"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionVerticalLayoutData => [new SqlTestCase(
        expectedSql: ["""
            SELECT * FROM Users WHERE A IN (!!100 ;
               !!101) AND L IN (!!102 ;
               !!103) AND R IN (!!104 ;
               !!105) AND E IN (!!106 ;
               !!107)
            """],
        expectedParameters: [10, 20, 30, 40, 50, 60, 70, 80]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsIntegerData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (!!100, !!101) AND F2 IN (!!102, !!103, !!104)"],
        expectedParameters: [(long)ParameterTestFlags.Read, (long)(ParameterTestFlags.Write | ParameterTestFlags.Admin), (long)ParameterTestFlags.Read, null, (long)ParameterTestFlags.Write]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionEnumsStringData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE F1 IN (!!100, !!101) AND F2 IN (!!102, !!103, !!104)"],
        expectedParameters: ["Read", "Write, Admin", "Read", null, "Write"]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionCacheOverflowData => [new SqlTestCase(
        expectedSql: [$"SELECT * FROM Users WHERE Id IN ({string.Join(", ", Enumerable.Range(100, 135).Select(static i => $"!!{i}"))})"],
        expectedParameters: Enumerable.Range(0, 135).Cast<object?>().ToArray()
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionParameterLimitData => [new SqlTestCase(
        expectedExceptionType: typeof(SqlParameterLimitException)
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionAfterDeferredFragmentData => [new SqlTestCase(
        expectedSql: ["SELECT * FROM Users WHERE EXISTS (SELECT Id FROM Tenants WHERE TenantId = !!100) AND Id IN (!!101, !!102) AND Status = !!103"],
        expectedParameters: [99, 10, 20, 1]
    )];
}

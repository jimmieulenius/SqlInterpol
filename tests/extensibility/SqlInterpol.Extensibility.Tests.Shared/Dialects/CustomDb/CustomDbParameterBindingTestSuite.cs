using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Extensibility.Tests.Dialects.CustomDb;

public partial class CustomDbParameterBindingTestSuite : IParameterBindingTestSuite
{
    public SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) =>
#if CSHARP14_EXTENSION_TYPES
        SqlBuilder.CustomDb(options);
#else
        SqlBuilderFactory.CustomDb(options);
#endif

    public static TheoryData<SqlTestCase> TypedNullsData => [new SqlTestCase(
        expectedSql: ["INSERT INTO <<ParamProbes>> (<<Id>>, <<NullableCount>>, <<Label>>, <<Payload>>) VALUES (!!100, !!101, !!102, !!103)"],
        expectedParameters: [10, null, null, null]
    )];

    public static TheoryData<SqlTestCase> ExplicitInputMetadataData => [new SqlTestCase(
        expectedSql: ["INSERT INTO <<ParamProbes>> (<<Id>>, <<Label>>, <<Amount>>) VALUES (!!100, !!101, !!102)"],
        expectedParameters: [11, "SKU-01", 12.34m]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerFormatData => [new SqlTestCase(
        expectedSql: ["INSERT INTO <<ParamProbes>> (<<Id>>, <<FlagsInt>>, <<NullableCount>>) VALUES (!!100, !!101, !!102)"],
        expectedParameters: [12, (long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringFormatData => [new SqlTestCase(
        expectedSql: ["INSERT INTO <<ParamProbes>> (<<Id>>, <<FlagsText>>, <<Label>>) VALUES (!!100, !!101, !!102)"],
        expectedParameters: [13, "Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionsAndEnumsData => [new SqlTestCase(
        expectedSql: ["SELECT <<ParamProbes>>.<<Id>>, <<ParamProbes>>.<<Label>> FROM <<ParamProbes>> WHERE <<ParamProbes>>.<<Id>> IN (!!100, !!101, !!102) AND <<ParamProbes>>.<<FlagsInt>> IN (!!103, !!104) ORDER BY <<ParamProbes>>.<<Id>>"],
        expectedParameters: [1, 2, 3, (long)ParameterTestFlags.Read, (long)(ParameterTestFlags.Read | ParameterTestFlags.Admin)]
    )];

    public static TheoryData<SqlTestCase> ChainedAppendSequencingData => [new SqlTestCase(
        expectedSql: ["SELECT <<ParamProbes>>.<<Id>>, <<ParamProbes>>.<<Label>> FROM <<ParamProbes>> WHERE <<ParamProbes>>.<<Id>> IN (!!100, !!101, !!102) AND <<ParamProbes>>.<<Amount>> >= !!103 AND <<ParamProbes>>.<<Label>> <> !!104 ORDER BY <<ParamProbes>>.<<Id>>"],
        expectedParameters: [1, 2, 3, 15.00m, "Gamma"]
    )];
}

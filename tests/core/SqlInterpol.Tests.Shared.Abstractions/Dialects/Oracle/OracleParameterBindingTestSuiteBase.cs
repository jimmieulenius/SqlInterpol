using SqlInterpol.Configuration;
using SqlInterpol.Testing.Specifications;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Tests.Dialects.Oracle;

public abstract partial class OracleParameterBindingTestSuiteBase : IParameterBindingTestSuite
{
    public virtual SqlBuilder CreateBuilder(SqlInterpolOptions? options = null) => SqlBuilder.Oracle(options);

    public static TheoryData<SqlTestCase> TypedNullsData => [new SqlTestCase(
        expectedSql: ["INSERT INTO \"ParamProbes\" (\"Id\", \"NullableCount\", \"Label\", \"Payload\") VALUES (:0, :1, :2, :3)"],
        expectedParameters: [10, null, null, null]
    )];

    public static TheoryData<SqlTestCase> ExplicitInputMetadataData => [new SqlTestCase(
        expectedSql: ["INSERT INTO \"ParamProbes\" (\"Id\", \"Label\", \"Amount\") VALUES (:0, :1, :2)"],
        expectedParameters: [11, "SKU-01", 12.34m]
    )];

    public static TheoryData<SqlTestCase> EnumIntegerFormatData => [new SqlTestCase(
        expectedSql: ["INSERT INTO \"ParamProbes\" (\"Id\", \"FlagsInt\", \"NullableCount\") VALUES (:0, :1, :2)"],
        expectedParameters: [12, (long)(ParameterTestFlags.Read | ParameterTestFlags.Admin), null]
    )];

    public static TheoryData<SqlTestCase> EnumStringFormatData => [new SqlTestCase(
        expectedSql: ["INSERT INTO \"ParamProbes\" (\"Id\", \"FlagsText\", \"Label\") VALUES (:0, :1, :2)"],
        expectedParameters: [13, "Read, Admin", null]
    )];

    public static TheoryData<SqlTestCase> ScalarCollectionsAndEnumsData => [new SqlTestCase(
        expectedSql: ["SELECT \"ParamProbes\".\"Id\", \"ParamProbes\".\"Label\" FROM \"ParamProbes\" WHERE \"ParamProbes\".\"Id\" IN (:0, :1, :2) AND \"ParamProbes\".\"FlagsInt\" IN (:3, :4) ORDER BY \"ParamProbes\".\"Id\""],
        expectedParameters: [1, 2, 3, (long)ParameterTestFlags.Read, (long)(ParameterTestFlags.Read | ParameterTestFlags.Admin)]
    )];

    public static TheoryData<SqlTestCase> ChainedAppendSequencingData => [new SqlTestCase(
        expectedSql: ["SELECT \"ParamProbes\".\"Id\", \"ParamProbes\".\"Label\" FROM \"ParamProbes\" WHERE \"ParamProbes\".\"Id\" IN (:0, :1, :2) AND \"ParamProbes\".\"Amount\" >= :3 AND \"ParamProbes\".\"Label\" <> :4 ORDER BY \"ParamProbes\".\"Id\""],
        expectedParameters: [1, 2, 3, 15.00m, "Gamma"]
    )];
}

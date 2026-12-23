using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Testing.Specifications;

[Flags]
public enum ParameterTestFlags : long
{
    None = 0,
    Read = 1,
    Write = 2,
    Admin = 1L << 40
}

public interface IParametersTestSuite : ISqlTestSuiteBase
{
    static abstract TheoryData<SqlTestCase> SingleParameterData { get; }
    static abstract TheoryData<SqlTestCase> NullParameterData { get; }
    static abstract TheoryData<SqlTestCase> CollectionParameterData { get; }
    static abstract TheoryData<SqlTestCase> ExplicitSqlArgData { get; }
    static abstract TheoryData<SqlTestCase> ZeroParameterData { get; }
    static abstract TheoryData<SqlTestCase> TypedNullParametersData { get; }
    static abstract TheoryData<SqlTestCase> EnumIntegerParametersData { get; }
    static abstract TheoryData<SqlTestCase> EnumStringParametersData { get; }
    static abstract TheoryData<SqlTestCase> ParameterPrefixOverrideData { get; }
    static abstract TheoryData<SqlTestCase> InputAndOutputWrappersData { get; }
    static abstract TheoryData<SqlTestCase> ParameterNameCacheData { get; }
    static abstract TheoryData<SqlTestCase> OutputConversionData { get; }
    static abstract TheoryData<SqlTestCase> BinderDbTypeInferenceData { get; }
    static abstract TheoryData<string, SqlTestCase> UnsizedOutputValidationData { get; }
    static abstract TheoryData<SqlTestCase> ReaderDeferredOutputData { get; }
    static abstract TheoryData<SqlTestCase> ReaderExplicitStrategyData { get; }
    static abstract TheoryData<SqlTestCase> ManualReturningIntoData { get; }
    static abstract TheoryData<SqlTestCase> MultiRowInsertReturningData { get; }
    static abstract TheoryData<SqlTestCase> SynthesizedReturningReaderData { get; }
    static abstract TheoryData<SqlTestCase> ChainedAppendParametersData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionShapesData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionNullsAndBinaryData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionVerticalLayoutData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionEnumsIntegerData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionEnumsStringData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionCacheOverflowData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionParameterLimitData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionAfterDeferredFragmentData { get; }
}

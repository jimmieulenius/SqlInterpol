using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Testing.Specifications;

public interface IParameterBindingTestSuite : ISqlTestSuiteBase
{
    static abstract TheoryData<SqlTestCase> TypedNullsData { get; }
    static abstract TheoryData<SqlTestCase> ExplicitInputMetadataData { get; }
    static abstract TheoryData<SqlTestCase> EnumIntegerFormatData { get; }
    static abstract TheoryData<SqlTestCase> EnumStringFormatData { get; }
    static abstract TheoryData<SqlTestCase> ScalarCollectionsAndEnumsData { get; }
    static abstract TheoryData<SqlTestCase> ChainedAppendSequencingData { get; }
}

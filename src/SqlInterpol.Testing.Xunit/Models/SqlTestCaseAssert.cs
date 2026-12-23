using System.Globalization;
using System.Text.Json;
using Xunit;
using Xunit.Sdk;

namespace SqlInterpol.Testing.Xunit;

/// <summary>
/// Provides contextual assertions for a specific <see cref="SqlTestCase"/> execution.
/// </summary>
public sealed class SqlTestCaseAssert
{
    private const double RelativeFloatTolerance = 1e-12;

    private static readonly string[] TemporalFormats =
    [
        "yyyy-MM-dd",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy-MM-ddTHH:mm:ssK",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFFK",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd HH:mm:ssK",
        "yyyy-MM-dd HH:mm:ss.FFFFFFFK"
    ];

    private static readonly string[] TimeOnlyFormats =
    [
        "HH:mm:ss",
        "HH:mm:ss.FFFFFFF"
    ];

    private readonly SqlTestCase _testCase;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqlTestCaseAssert"/> class.
    /// </summary>
    /// <param name="testCase">The test case to assert against.</param>
    public SqlTestCaseAssert(SqlTestCase testCase)
    {
        _testCase = testCase;
    }

    /// <summary>
    /// Verifies that the actual generated SQL matches the expected SQL across all execution batches.
    /// </summary>
    public void Sql()
    {
        Assert.NotEmpty(_testCase.ActualSql);
        Assert.NotNull(_testCase.ExpectedSql);

        // Ensure the test generated the exact number of queries expected
        Assert.Equal(_testCase.ExpectedSql!.Length, _testCase.ActualSql.Count);

        for (int i = 0; i < _testCase.ExpectedSql.Length; i++)
        {
            // Defer to the standardized SqlAssert string matcher
            SqlAssert.MatchesSql(_testCase.ExpectedSql[i], _testCase.ActualSql[i]);
        }
    }

    /// <summary>
    /// Verifies that the parameters bound to the first generated query match the expected parameters.
    /// </summary>
    public void Parameters()
    {
        if (_testCase.ExpectedParameters == null || _testCase.ExpectedParameters.Length == 0)
            return; // No parameters to verify

        Assert.NotEmpty(_testCase.ActualParametersList);

        // Validates parameters against the first query in the sequence
        var actualParams = _testCase.ActualParametersList[0];

        // Defer to the standardized SqlAssert parameter matcher
        SqlAssert.MatchesParameters(_testCase.ExpectedParameters, actualParams);
    }

    /// <summary>
    /// Verifies that the expected exception was thrown during query generation.
    /// </summary>
    public void Exception()
    {
        Assert.NotNull(_testCase.ExpectedExceptionType);
        Assert.NotEmpty(_testCase.ActualExceptions);

        var actualException = _testCase.ActualExceptions[0];

        Assert.IsType(_testCase.ExpectedExceptionType!, actualException);

        if (!string.IsNullOrEmpty(_testCase.ExpectedExceptionMessage))
        {
            Assert.Equal(_testCase.ExpectedExceptionMessage, actualException.Message);
        }
    }

    /// <summary>
    /// Verifies the structural shape, row count, and exact data values of the database response,
    /// if E2E execution occurred.
    /// </summary>
    public void Data()
    {
        // Only run these assertions if we are running in an E2E context with an active live database
        if (SqlTestCase.CurrentConnection.Value == null || _testCase.ExpectedData == null)
            return;

        // Surface unexpected database execution exceptions instead of failing with a null ActualDataJson
        if (_testCase.ExpectedExceptionType == null && _testCase.ActualExceptions.Count > 0)
        {
            var ex = _testCase.ActualExceptions[0];
            throw new XunitException($"Database execution failed with {ex.GetType().Name}: {ex.Message}", ex);
        }

        // Verify the schema structure (column names and order, case-insensitive across engines)
        if (_testCase.ExpectedData.Columns != null)
        {
            Assert.NotNull(_testCase.ActualColumns);
            Assert.Equal(_testCase.ExpectedData.Columns, _testCase.ActualColumns, StringComparer.OrdinalIgnoreCase);
        }

        // Verify the number of rows returned/affected
        if (_testCase.ExpectedData.RowCount.HasValue)
        {
            Assert.NotNull(_testCase.ActualRowCount);
            Assert.Equal(_testCase.ExpectedData.RowCount.Value, _testCase.ActualRowCount.Value);
        }

        // Verify the data values via AOT-safe structural JSON comparison
        if (_testCase.ExpectedData.DataJson != null)
        {
            Assert.NotNull(_testCase.ActualDataJson);

            using var expectedDoc = JsonDocument.Parse(_testCase.ExpectedData.DataJson);
            using var actualDoc = JsonDocument.Parse(_testCase.ActualDataJson!);

            AssertJsonEquals(expectedDoc.RootElement, actualDoc.RootElement, "$");
        }

        // Verify post-execution Output / InputOutput parameter values
        if (_testCase.ExpectedData.OutputParametersJson != null)
        {
            Assert.NotNull(_testCase.ActualOutputParametersJson);

            using var expectedOutDoc = JsonDocument.Parse(_testCase.ExpectedData.OutputParametersJson);
            using var actualOutDoc = JsonDocument.Parse(_testCase.ActualOutputParametersJson!);

            AssertJsonEquals(expectedOutDoc.RootElement, actualOutDoc.RootElement, "$outputParameters");
        }
    }

    private static void AssertJsonEquals(JsonElement expected, JsonElement actual, string path)
    {
        if (expected.ValueKind != actual.ValueKind)
        {
            // Allow engines without native boolean types (e.g., SQLite INTEGER, Oracle NUMBER(1)) to match 0/1
            if (IsEquivalentBoolAndNumber(expected, actual))
                return;

            throw new XunitException(
                $"JSON type mismatch at '{path}': expected {expected.ValueKind} ({expected.GetRawText()}), " +
                $"but got {actual.ValueKind} ({actual.GetRawText()}).");
        }

        switch (expected.ValueKind)
        {
            case JsonValueKind.Array:
                var expectedLength = expected.GetArrayLength();
                var actualLength = actual.GetArrayLength();
                if (expectedLength != actualLength)
                {
                    throw new XunitException(
                        $"Row/array length mismatch at '{path}': expected {expectedLength}, but got {actualLength}.");
                }

                for (int i = 0; i < expectedLength; i++)
                {
                    AssertJsonEquals(expected[i], actual[i], $"{path}[{i}]");
                }
                break;

            case JsonValueKind.Object:
                var expectedProps = expected.EnumerateObject().ToList();
                var actualProps = actual.EnumerateObject().ToList();

                if (expectedProps.Count != actualProps.Count)
                {
                    var expNames = string.Join(", ", expectedProps.Select(p => p.Name));
                    var actNames = string.Join(", ", actualProps.Select(p => p.Name));
                    throw new XunitException(
                        $"Column count mismatch at '{path}': expected [{expNames}], but got [{actNames}].");
                }

                foreach (var expProp in expectedProps)
                {
                    if (!TryGetPropertyCaseInsensitive(actual, actualProps, expProp.Name, out var actValue))
                    {
                        var actNames = string.Join(", ", actualProps.Select(p => p.Name));
                        throw new XunitException(
                            $"Missing column '{expProp.Name}' at '{path}'. Actual columns: [{actNames}].");
                    }

                    AssertJsonEquals(expProp.Value, actValue, $"{path}.{expProp.Name}");
                }
                break;

            case JsonValueKind.Number:
                AssertNumbersEqual(expected, actual, path);
                break;

            case JsonValueKind.String:
                AssertStringsEqual(expected.GetString(), actual.GetString(), path);
                break;

            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                break;
        }
    }

    private static bool TryGetPropertyCaseInsensitive(
        JsonElement actual,
        List<JsonProperty> actualProps,
        string propertyName,
        out JsonElement value)
    {
        if (actual.TryGetProperty(propertyName, out value))
            return true;

        foreach (var prop in actualProps)
        {
            if (string.Equals(prop.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static void AssertNumbersEqual(JsonElement expected, JsonElement actual, string path)
    {
        // Fast, exact path for integers so large 64-bit values never lose precision to double tolerance
        if (expected.TryGetInt64(out var expLong) && actual.TryGetInt64(out var actLong))
        {
            if (expLong != actLong)
            {
                throw new XunitException(
                    $"Numeric mismatch at '{path}': expected {expLong}, but got {actLong}.");
            }

            return;
        }

        var expRaw = expected.GetRawText();
        var actRaw = actual.GetRawText();
        var isExactIntegerLiteral = !HasFractionOrExponent(expRaw) && !HasFractionOrExponent(actRaw);

        if (expected.TryGetDecimal(out var expDec) && actual.TryGetDecimal(out var actDec))
        {
            if (expDec == actDec)
                return;

            if (isExactIntegerLiteral)
            {
                throw new XunitException(
                    $"Numeric mismatch at '{path}': expected {expDec}, but got {actDec}.");
            }
        }

        // Handle IEEE 754 floating-point representation differences (e.g., SQLite REAL double vs C# decimal)
        if (expected.TryGetDouble(out var expDouble) && actual.TryGetDouble(out var actDouble))
        {
            if (expDouble.Equals(actDouble))
                return;

            var scale = Math.Max(1.0, Math.Max(Math.Abs(expDouble), Math.Abs(actDouble)));
            if (Math.Abs(expDouble - actDouble) <= RelativeFloatTolerance * scale)
                return;
        }

        throw new XunitException(
            $"Numeric mismatch at '{path}': expected {expRaw}, but got {actRaw}.");
    }

    private static void AssertStringsEqual(string? expected, string? actual, string path)
    {
        if (string.Equals(expected, actual, StringComparison.Ordinal))
            return;

        if (expected is not null && actual is not null)
        {
            if (TryParseGuid(expected, out var expGuid) &&
                TryParseGuid(actual, out var actGuid) &&
                expGuid == actGuid)
            {
                return;
            }

            if (TryParseTemporal(expected, out var expTime) &&
                TryParseTemporal(actual, out var actTime) &&
                expTime == actTime)
            {
                return;
            }

            if (TryParseTimeOnly(expected, out var expTimeOnly) &&
                TryParseTimeOnly(actual, out var actTimeOnly) &&
                expTimeOnly == actTimeOnly)
            {
                return;
            }
        }

        throw new XunitException(
            $"String mismatch at '{path}': expected \"{expected}\", but got \"{actual}\".");
    }

    private static bool HasFractionOrExponent(string rawNumber) =>
        rawNumber.IndexOfAny(['.', 'e', 'E']) >= 0;

    private static bool TryParseGuid(string value, out Guid guid)
    {
        if (value.Length is 32 or 36 or 38 && Guid.TryParse(value, out guid))
            return true;

        guid = default;
        return false;
    }

    private static bool TryParseTemporal(string value, out DateTimeOffset result) =>
        DateTimeOffset.TryParseExact(
            value,
            TemporalFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out result);

    private static bool TryParseTimeOnly(string value, out TimeOnly result) =>
        TimeOnly.TryParseExact(
            value,
            TimeOnlyFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out result);

    private static bool IsEquivalentBoolAndNumber(JsonElement a, JsonElement b)
    {
        if (a.ValueKind is JsonValueKind.True or JsonValueKind.False && b.ValueKind == JsonValueKind.Number)
        {
            return b.TryGetDecimal(out var num) && (num == 0m || num == 1m) &&
                   ((a.ValueKind == JsonValueKind.True) == (num == 1m));
        }

        if (b.ValueKind is JsonValueKind.True or JsonValueKind.False && a.ValueKind == JsonValueKind.Number)
        {
            return a.TryGetDecimal(out var num) && (num == 0m || num == 1m) &&
                   ((b.ValueKind == JsonValueKind.True) == (num == 1m));
        }

        return false;
    }
}
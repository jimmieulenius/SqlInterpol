using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Data;
using SqlInterpol.AdoNet;
using SqlInterpol.Configuration;
using SqlInterpol.Segments;
using SqlInterpol.Testing.Xunit;
using Xunit;

namespace SqlInterpol.Testing.Specifications;

[SqlTestSuite(typeof(IParametersTestSuite))]
public abstract partial class ParametersTestSuite
{
    [SqlGeneratorIgnore]
    public abstract SqlBuilder CreateBuilder(SqlInterpolOptions? options = null);

    [SqlTest(nameof(IParametersTestSuite.SingleParameterData))]
    public void Parameters_ImplicitPrimitiveValues(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int id = 42;
        string name = "Test";

        testCase.Act(() => db.Append($"SELECT * FROM Users WHERE Id = {id} AND Name = {name}").Build());
        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.NullParameterData))]
    public void Parameters_NullValue(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        string? name = null;

        testCase.Act(() => db.Append($"SELECT * FROM Users WHERE Name = {name}").Build());
        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.CollectionParameterData))]
    public void Parameters_CollectionValue_ExpandsToInClause(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int[] ids = [1, 2, 3];

        testCase.Act(() => db.Append($"SELECT * FROM Users WHERE Id IN ({ids})").Build());
        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.ExplicitSqlArgData))]
    public void Parameters_ExplicitSqlArg(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        string name = "Alice";

        testCase.Act(() =>
        {
#pragma warning disable SQLIG10
            return db.Append($"SELECT * FROM Users WHERE Name = {Sql.Arg("userName")}").Build(new { userName = name });
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }

    [SqlTest(nameof(IParametersTestSuite.ZeroParameterData))]
    public void Parameters_ZeroParameters_ReturnsEmptyCollection(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT 1").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Empty(result.Parameters);
        Assert.True(result.Parameters.AsSpan().IsEmpty);
    }

    [SqlTest(nameof(IParametersTestSuite.TypedNullParametersData))]
    public void Parameters_NullValues_PreserveDeclaredClrType(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        byte[]? binary = null;
        long? userId = null;
        string? note = null;
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {binary}, {userId}, {note}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        if (testCase.ExpectedExceptionType is not null) return;

        Assert.NotNull(result);
        Assert.Equal(3, result.Parameters.Count);
        Assert.Null(result.Parameters[0].Value);
        Assert.Equal(typeof(byte[]), result.Parameters[0].ClrType);
        Assert.Null(result.Parameters[1].Value);
        Assert.Equal(typeof(long?), result.Parameters[1].ClrType);
        Assert.Null(result.Parameters[2].Value);
        Assert.Equal(typeof(string), result.Parameters[2].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.EnumIntegerParametersData))]
    public void Parameters_EnumFlagsAndNullable_IntegerFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.Integer;

        var flags = ParameterTestFlags.Read | ParameterTestFlags.Admin;
        ParameterTestFlags? nullFlags = null;
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {flags}, {nullFlags}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(typeof(long), result.Parameters[0].ClrType);
        Assert.Equal(typeof(long), result.Parameters[1].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.EnumStringParametersData))]
    public void Parameters_EnumFlagsAndNullable_StringFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.String;

        var flags = ParameterTestFlags.Read | ParameterTestFlags.Admin;
        ParameterTestFlags? nullFlags = null;
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {flags}, {nullFlags}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(typeof(string), result.Parameters[0].ClrType);
        Assert.Equal(typeof(string), result.Parameters[1].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.ParameterPrefixOverrideData))]
    public void Parameters_PrefixOverride(SqlTestCase testCase)
    {
        var db = CreateBuilder(new SqlInterpolOptions { ParameterPrefixOverride = "$arg" });

        testCase.Act(() => db.Append($"SELECT {42}").Build());
        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.InputAndOutputWrappersData))]
    public void Parameters_InputAndOutputWrappers_CaptureMetadata(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outId = db.ParameterOut<int>();
        var inOutTotal = db.ParameterInOut(12.34m, precision: 18, scale: 2);
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"CALL CreateOrder({db.Parameter("SKU-01", DbType.AnsiString, size: 32)}, {outId}, {inOutTotal})").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        if (testCase.ExpectedExceptionType is not null) return;

        Assert.NotNull(result);
        Assert.Equal(3, result.Parameters.Count);

        ref readonly var p0 = ref result.Parameters[0];
        Assert.Equal("SKU-01", p0.Value);
        Assert.Equal(typeof(string), p0.ClrType);
        Assert.Equal(ParameterDirection.Input, p0.Direction);
        Assert.Equal(DbType.AnsiString, p0.DbType);
        Assert.Equal(32, p0.Size);
        Assert.False(p0.IsOutput);

        ref readonly var p1 = ref result.Parameters[1];
        Assert.Null(p1.Value);
        Assert.Equal(typeof(int), p1.ClrType);
        Assert.Equal(ParameterDirection.Output, p1.Direction);
        Assert.True(p1.IsOutput);

        ref readonly var p2 = ref result.Parameters[2];
        Assert.Equal(12.34m, p2.Value);
        Assert.Equal(typeof(decimal), p2.ClrType);
        Assert.Equal(ParameterDirection.InputOutput, p2.Direction);
        Assert.Equal((byte)18, p2.Precision);
        Assert.Equal((byte)2, p2.Scale);
        Assert.True(p2.IsOutput);
    }

    [SqlTest(nameof(IParametersTestSuite.ParameterNameCacheData))]
    public void Parameters_DialectNameCache_ReusesCachedNamesAndSupportsOverflow(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var dialect = db.Context.Dialect;

        Assert.Same(dialect.GetParameterName(0), dialect.GetParameterName(0));
        Assert.Same(dialect.GetParameterName(127), dialect.GetParameterName(127));

        testCase.Act(() => new SqlQueryResult(dialect.GetParameterName(128)));
        testCase.Assert();
    }

    [SqlTest(nameof(IParametersTestSuite.OutputConversionData))]
    public void Parameters_OutputConversion_HandlesNonIConvertibleTypesEnumsAndDbNull(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outGuidBytes = db.ParameterOut<Guid>(size: 16);
        var outGuidStr = db.ParameterOut<Guid>(size: 36);
        var outDateOnly = db.ParameterOut<DateOnly>();
        var outTimeOnly = db.ParameterOut<TimeOnly>();
        var outDto = db.ParameterOut<DateTimeOffset>();
        var outEnumStr = db.ParameterOut<ParameterTestFlags>(size: 64);
        var outEnumDecimal = db.ParameterOut<ParameterTestFlags>();
        var outObj = db.ParameterOut<object>(size: -1);
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append(
                $"SELECT {outGuidBytes}, {outGuidStr}, {outDateOnly}, {outTimeOnly}, {outDto}, {outEnumStr}, {outEnumDecimal}, {outObj}")
                .Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        var expectedGuid = Guid.NewGuid();
        result.Parameters[0].SetOutputValue(expectedGuid.ToByteArray());
        result.Parameters[1].SetOutputValue(expectedGuid.ToString());
        result.Parameters[2].SetOutputValue(new DateTime(2026, 12, 3));
        result.Parameters[3].SetOutputValue(new TimeSpan(14, 30, 0));
        result.Parameters[4].SetOutputValue("2026-12-03T14:30:00+01:00");
        result.Parameters[5].SetOutputValue("Read, Write");
        result.Parameters[6].SetOutputValue(3m);
        result.Parameters[7].SetOutputValue(DBNull.Value);

        Assert.Equal(expectedGuid, outGuidBytes.Value);
        Assert.Equal(expectedGuid, outGuidStr.Value);
        Assert.Equal(new DateOnly(2026, 12, 3), outDateOnly.Value);
        Assert.Equal(new TimeOnly(14, 30, 0), outTimeOnly.Value);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 14, 30, 0, TimeSpan.FromHours(1)), outDto.Value);
        Assert.Equal(ParameterTestFlags.Read | ParameterTestFlags.Write, outEnumStr.Value);
        Assert.Equal(ParameterTestFlags.Read | ParameterTestFlags.Write, outEnumDecimal.Value);
        Assert.Null(outObj.Value);
    }

    [SqlTest(nameof(IParametersTestSuite.BinderDbTypeInferenceData))]
    public void Parameters_Binder_InfersDbTypeOnlyForNullAndOutput(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var utcTimestamp = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
        byte[]? nullBytes = null;
        var outId = db.ParameterOut<long>();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {utcTimestamp}, {nullBytes}, {outId}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        using var cmd = new FakeDbCommand();
        var (startIndex, hasOutputs) = SqlParameterBinder.Bind(cmd, result.Parameters, db.Context.Dialect);

        Assert.Equal(0, startIndex);
        Assert.True(hasOutputs);
        Assert.Equal(3, cmd.Parameters.Count);

        var p0 = (FakeDbParameter)cmd.Parameters[0];
        Assert.False(p0.DbTypeWasExplicitlySet);
        Assert.Equal(utcTimestamp, p0.Value);

        var p1 = (FakeDbParameter)cmd.Parameters[1];
        Assert.True(p1.DbTypeWasExplicitlySet);
        Assert.Equal(DbType.Binary, p1.DbType);
        Assert.Equal(DBNull.Value, p1.Value);

        var p2 = (FakeDbParameter)cmd.Parameters[2];
        Assert.True(p2.DbTypeWasExplicitlySet);
        Assert.Equal(DbType.Int64, p2.DbType);
        Assert.Equal(ParameterDirection.Output, p2.Direction);
    }

    [SqlTest(nameof(IParametersTestSuite.UnsizedOutputValidationData))]
    public void Parameters_Binder_ValidatesUnsizedOutputsPerDialect(string outputType, SqlTestCase testCase)
    {
        var db = CreateBuilder();

        testCase.Act(() =>
        {
            var result = outputType switch
            {
                "decimal" => db.Append($"SELECT {db.ParameterOut<decimal>()}").Build(),
                "string"  => db.Append($"SELECT {db.ParameterOut<string>()}").Build(),
                "binary"  => db.Append($"SELECT {db.ParameterOut<byte[]>()}").Build(),
                _ => throw new ArgumentOutOfRangeException(nameof(outputType))
            };

            using var cmd = new FakeDbCommand();
            SqlParameterBinder.Bind(cmd, result.Parameters, db.Context.Dialect);
            Assert.Single(cmd.Parameters);
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        var sizedDb = CreateBuilder();
        var okDec = sizedDb.ParameterOut<decimal>(precision: 18, scale: 4);
        var okStr = sizedDb.ParameterOut<string>(size: -1);
        var okBin = sizedDb.ParameterOut<byte[]>(size: 256);
        var sizedResult = sizedDb.Append($"SELECT {okDec}, {okStr}, {okBin}").Build();
        sizedDb.AssertAotIntercepted();

        using var okCmd = new FakeDbCommand();
        SqlParameterBinder.Bind(okCmd, sizedResult.Parameters, sizedDb.Context.Dialect);
        Assert.Equal(3, okCmd.Parameters.Count);
    }

    [SqlTest(nameof(IParametersTestSuite.ReaderDeferredOutputData))]
    public void Parameters_ExecuteReader_ReadsOutputParametersOnlyAfterReaderDisposal(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outTotal = db.ParameterOut<int>();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {outTotal}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();
        Assert.NotNull(result);

        using var conn = new FakeDbConnection(onReaderDisposed: cmd =>
        {
            cmd.Parameters[0].Value = 777;
        });

        using (var reader = conn.ExecuteReader(result))
        {
            Assert.False(reader.Read());
            Assert.Equal(0, outTotal.Value);
        }

        Assert.Equal(777, outTotal.Value);
    }

    [SqlTest(nameof(IParametersTestSuite.ReaderExplicitStrategyData))]
    public async Task Parameters_ExecuteReader_ForwardsExplicitBinderStrategy(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outTotal = db.ParameterOut<int>();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT {outTotal}").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();
        Assert.NotNull(result);

        // 1. Sync ExecuteReader + Dispose()
        var syncStrategy = new ExplicitReaderTestStrategy(888);
        using (var conn = new FakeDbConnection(onReaderDisposed: _ => { }))
        {
            using (var reader = conn.ExecuteReader(result, strategy: syncStrategy))
            {
                Assert.False(reader.Read());
                Assert.Equal(0, syncStrategy.PopulateCallCount);
                Assert.Equal(0, syncStrategy.NormalizeCallCount);
                Assert.Equal(0, outTotal.Value);
            }
        }

        Assert.Equal(1, syncStrategy.PopulateCallCount);
        Assert.Equal(1, syncStrategy.NormalizeCallCount);
        Assert.Equal(888, outTotal.Value);

        // 2. Async ExecuteReaderAsync + DisposeAsync()
        var asyncDb = CreateBuilder();
        var asyncOutTotal = asyncDb.ParameterOut<int>();
        var asyncResult = asyncDb.Append($"SELECT {asyncOutTotal}").Build();
        asyncDb.AssertAotIntercepted();

        var asyncStrategy = new ExplicitReaderTestStrategy(999);
        await using (var asyncConn = new FakeDbConnection(onReaderDisposed: _ => { }))
        {
            await using (var asyncReader = await asyncConn.ExecuteReaderAsync(asyncResult, strategy: asyncStrategy))
            {
                Assert.False(await asyncReader.ReadAsync());
                Assert.Equal(0, asyncStrategy.PopulateCallCount);
                Assert.Equal(0, asyncStrategy.NormalizeCallCount);
                Assert.Equal(0, asyncOutTotal.Value);
            }
        }

        Assert.Equal(1, asyncStrategy.PopulateCallCount);
        Assert.Equal(1, asyncStrategy.NormalizeCallCount);
        Assert.Equal(999, asyncOutTotal.Value);

        // 3. Default-options builder with AOT fast-chunk SELECT + WHERE parameter
        // (Regression guard when CanBypassPipeline returns false, e.g. Firebird without UntypedSelectParameters)
        var defaultDb = new SqlBuilder(db.Context.Dialect);
        defaultDb.Entity<ParameterProduct>(out var pp);
        var fastChunkFallbackResult = defaultDb.Append($$"""
            SELECT {{pp.Id}}
            FROM {{pp}}
            WHERE {{pp.Id}} = {{1}}
            """).Build();
        defaultDb.AssertAotIntercepted();
        Assert.NotEmpty(fastChunkFallbackResult.Sql);
        Assert.Contains("SELECT", fastChunkFallbackResult.Sql, StringComparison.Ordinal);
        Assert.Single(fastChunkFallbackResult.Parameters);
    }

    [SqlTest(nameof(IParametersTestSuite.ManualReturningIntoData))]
    public void Parameters_ManualReturningInto_RespectsDialectSupport(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outId = db.ParameterOut<int>();
        var dto = new { Name = "Widget", CategoryId = 5, Price = 14.50m };
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            db.Entity<ParameterProduct>(out var p);
#pragma warning disable SQLIG10
            result = db.Append($$"""
                INSERT INTO {{p}} {{dto}}
                RETURNING {{p.Id}} INTO {{outId}}
                """).Build();
            return result;
#pragma warning restore SQLIG10
        });

        testCase.Assert();

        if (result is not null)
        {
            Assert.Equal(4, result.Parameters.Count);
            Assert.Equal(ParameterDirection.Output, result.Parameters[3].Direction);
            Assert.Null(result.Parameters[3].SourceColumn);

            result.Parameters[3].SetOutputValue(99);
            Assert.Equal(99, outId.Value);
        }
    }

    [SqlTest(nameof(IParametersTestSuite.MultiRowInsertReturningData))]
    public void Parameters_MultiRowInsertReturning_RespectsDialectEligibility(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var products = new[]
        {
            new { Name = "Prod1", CategoryId = 1, Price = 10m },
            new { Name = "Prod2", CategoryId = 2, Price = 20m }
        };

        testCase.Act(() =>
        {
            db.Entity<ParameterProduct>(out var p);
#pragma warning disable SQLIG10
            return db.Append($$"""
                INSERT INTO {{p}} VALUES {{products}}
                RETURNING {{p.Id}}
                """).Build();
#pragma warning restore SQLIG10
        });

        testCase.Assert();
    }

    [SqlTest(nameof(IParametersTestSuite.SynthesizedReturningReaderData))]
    public void Parameters_ReturningInto_SynthesizesReaderAndScalarWhenFieldCountIsZero(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var dto = new { Name = "Widget", CategoryId = 5, Price = 14.50m };
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            db.Entity<ParameterProduct>(out var p);
#pragma warning disable SQLIG10
            result = db.Append($$"""
                INSERT INTO {{p}} {{dto}}
                RETURNING {{p.Id}}, {{p.Name}}
                """).Build();
            return result;
#pragma warning restore SQLIG10
        });

        testCase.Assert();

        if (result is not null && db.Context.Dialect.SupportedFeatures.Contains(SqlFeature.ReturningInto))
        {
            using var conn = new FakeDbConnection(
                onReaderDisposed: cmd =>
                {
                    cmd.Parameters[3].Value = 42m;
                    cmd.Parameters[4].Value = "Widget";
                },
                onScalarExecuted: cmd =>
                {
                    cmd.Parameters[3].Value = 42;
                    cmd.Parameters[4].Value = "Widget";
                });

            using (var reader = conn.ExecuteReader(result))
            {
                Assert.Equal(2, reader.FieldCount);
                Assert.Equal("Id", reader.GetName(0));
                Assert.Equal("PROD_NAME", reader.GetName(1));
                Assert.True(reader.Read());
                Assert.Equal(42, reader.GetInt32(0));
                Assert.Equal("Widget", reader.GetString(1));
                Assert.False(reader.Read());
            }

            Assert.Equal(42, conn.ExecuteScalar(result));
        }
    }

    [SqlTest(nameof(IParametersTestSuite.ChainedAppendParametersData))]
    public void Parameters_ChainedAppend_SequencesScalarsCollectionsAndWrappers(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int[] ids = [10, 20];
        string? note = null;
        var outCount = db.ParameterOut<int>();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db
                .Append($"SELECT * FROM Users WHERE Active = {true}")
                .Append($" AND Id IN ({ids})")
                .Append($" AND Note = {note} AND Tag = {db.Parameter("VIP", DbType.AnsiString, size: 16)} AND Count = {outCount}")
                .Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(6, result.Parameters.Count);
        Assert.Equal(typeof(bool), result.Parameters[0].ClrType);
        Assert.Equal(typeof(int), result.Parameters[1].ClrType);
        Assert.Equal(typeof(int), result.Parameters[2].ClrType);
        Assert.Equal(typeof(string), result.Parameters[3].ClrType);
        Assert.Null(result.Parameters[3].Value);
        Assert.Equal(DbType.AnsiString, result.Parameters[4].DbType);
        Assert.Equal(16, result.Parameters[4].Size);
        Assert.Equal(ParameterDirection.Output, result.Parameters[5].Direction);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionShapesData))]
    public void Parameters_ScalarCollection_ShapesEmptySingleBoxCacheAndNullableElements(SqlTestCase testCase)
    {
        static IEnumerable<int> YieldLazy(params int[] items)
        {
            foreach (var item in items)
                yield return item;
        }

        var db = CreateBuilder();
        int[] emptyArr = [];
        int[] singleArr = [42];
        int[] boxBounds = [-2, -1, 0, 256, 257, 42];
        int?[] nullableInts = [7, null, 9];
        string?[] nullableStrings = ["alpha", null];

        List<int> emptyList = [];
        List<int> listIds = [10, 20];

        IReadOnlyList<int> emptyRo = new ReadOnlyCollection<int>([]);
        IReadOnlyList<int> singleRo = new ReadOnlyCollection<int>([30]);
        IReadOnlyList<int> multiRo = new ReadOnlyCollection<int>([31, 32]);

        ImmutableArray<int> immIds = [40, 41];
        ICollection<int> emptySet = new HashSet<int>();
        HashSet<int> singleSet = [50];

        IEnumerable<int> emptyLazy = YieldLazy();
        IEnumerable<int> singleLazy = YieldLazy(60);
        IEnumerable<int> multiLazy = YieldLazy(61, 62);
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"""
                SELECT * FROM Users
                WHERE A0 IN ({emptyArr}) AND A1 IN ({singleArr}) AND AB IN ({boxBounds})
                AND NI IN ({nullableInts}) AND NS IN ({nullableStrings})
                AND L0 IN ({emptyList}) AND L2 IN ({listIds})
                AND R0 IN ({emptyRo}) AND R1 IN ({singleRo}) AND R2 IN ({multiRo})
                AND IM IN ({immIds}) AND S0 IN ({emptySet}) AND S1 IN ({singleSet})
                AND E0 IN ({emptyLazy}) AND E1 IN ({singleLazy}) AND E2 IN ({multiLazy})
                """).Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(23, result.Parameters.Count);
        for (int i = 0; i <= 6; i++) Assert.Equal(typeof(int), result.Parameters[i].ClrType);
        for (int i = 7; i <= 9; i++) Assert.Equal(typeof(int?), result.Parameters[i].ClrType);
        for (int i = 10; i <= 11; i++) Assert.Equal(typeof(string), result.Parameters[i].ClrType);
        for (int i = 12; i <= 22; i++) Assert.Equal(typeof(int), result.Parameters[i].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionNullsAndBinaryData))]
    public void Parameters_ScalarCollection_NullReferencesByteArrayAndPolymorphicEnumerables(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int[]? nullArray = null;
        List<string>? nullList = null;
        IEnumerable<Guid>? nullEnumerable = null;
        byte[] directBytes = ParameterProduct.SampleBinaryPayload;
        IEnumerable<byte> polyByteArray = ParameterProduct.SampleBinaryPayload;
        IEnumerable<byte> polyByteList = new List<byte> { 8, 9 };
        IEnumerable<char> polyString = "abc";
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append(
                $"SELECT * FROM Users WHERE N1 = {nullArray} AND N2 = {nullList} AND N3 = {nullEnumerable} AND B1 = {directBytes} AND B2 = {polyByteArray} AND B3 IN ({polyByteList}) AND S = {polyString}")
                .Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(8, result.Parameters.Count);
        Assert.Equal(typeof(int[]), result.Parameters[0].ClrType);
        Assert.Equal(typeof(List<string>), result.Parameters[1].ClrType);
        Assert.Equal(typeof(IEnumerable<Guid>), result.Parameters[2].ClrType);
        Assert.Equal(typeof(byte[]), result.Parameters[3].ClrType);
        Assert.Same(directBytes, result.Parameters[3].Value);
        Assert.Equal(typeof(byte[]), result.Parameters[4].ClrType);
        Assert.Same(polyByteArray, result.Parameters[4].Value);
        Assert.Equal(typeof(byte), result.Parameters[5].ClrType);
        Assert.Equal(typeof(byte), result.Parameters[6].ClrType);
        Assert.Equal(typeof(string), result.Parameters[7].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionVerticalLayoutData))]
    public void Parameters_ScalarCollection_VerticalLayoutAndCustomSeparator(SqlTestCase testCase)
    {
        static IEnumerable<int> YieldLazy(params int[] items)
        {
            foreach (var item in items)
                yield return item;
        }

        var db = CreateBuilder(new SqlInterpolOptions
        {
            CollectionLayout = SqlCollectionLayout.Vertical,
            IndentSize = 3,
            CollectionSeparator = " ; "
        });

        int[] arr = [10, 20];
        List<int> list = [30, 40];
        IReadOnlyList<int> roList = new ReadOnlyCollection<int>([50, 60]);
        IEnumerable<int> lazy = YieldLazy(70, 80);

        testCase.Act(() =>
            db.Append($"SELECT * FROM Users WHERE A IN ({arr}) AND L IN ({list}) AND R IN ({roList}) AND E IN ({lazy})").Build());

        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionEnumsIntegerData))]
    public void Parameters_ScalarCollection_EnumsAndNullableEnums_IntegerFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.Integer;

        ParameterTestFlags[] nonNullFlags = [ParameterTestFlags.Read, ParameterTestFlags.Write | ParameterTestFlags.Admin];
        List<ParameterTestFlags?> nullableFlags = [ParameterTestFlags.Read, null, ParameterTestFlags.Write];
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT * FROM Users WHERE F1 IN ({nonNullFlags}) AND F2 IN ({nullableFlags})").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(5, result.Parameters.Count);
        for (int i = 0; i < 5; i++)
            Assert.Equal(typeof(long), result.Parameters[i].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionEnumsStringData))]
    public void Parameters_ScalarCollection_EnumsAndNullableEnums_StringFormat(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        db.Context.Options.EnumFormat = SqlEnumFormat.String;

        ParameterTestFlags[] nonNullFlags = [ParameterTestFlags.Read, ParameterTestFlags.Write | ParameterTestFlags.Admin];
        List<ParameterTestFlags?> nullableFlags = [ParameterTestFlags.Read, null, ParameterTestFlags.Write];
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT * FROM Users WHERE F1 IN ({nonNullFlags}) AND F2 IN ({nullableFlags})").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(5, result.Parameters.Count);
        for (int i = 0; i < 5; i++)
            Assert.Equal(typeof(string), result.Parameters[i].ClrType);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionCacheOverflowData))]
    public void Parameters_ScalarCollection_OverflowsParameterNameCache(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int[] large = Enumerable.Range(0, 135).ToArray();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"SELECT * FROM Users WHERE Id IN ({large})").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

        Assert.NotNull(result);
        Assert.Equal(135, result.Parameters.Count);
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionParameterLimitData))]
    public void Parameters_ScalarCollection_ExceedingMaxCountThrowsLimitException(SqlTestCase testCase)
    {
        var db = CreateBuilder(new SqlInterpolOptions { QueryParametersMaxCount = 3 });
        int[] exceedsLimit = [10, 20, 30, 40];

        testCase.Act(() => db.Append($"SELECT * FROM Users WHERE Id IN ({exceedsLimit})").Build());
        testCase.Assert();
        db.AssertAotIntercepted();
    }

    [SqlTest(nameof(IParametersTestSuite.ScalarCollectionAfterDeferredFragmentData))]
    public void Parameters_ScalarCollection_AfterDeferredFragmentPreservesLexicalOrder(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        int tenantId = 99;
        int[] ids = [10, 20];
        int trailingStatus = 1;
        var deferredSubquery = db.Fragment($"SELECT Id FROM Tenants WHERE TenantId = {tenantId}");

        testCase.Act(() =>
        {
#pragma warning disable SQLIG10
            db.Append($"SELECT * FROM Users WHERE EXISTS ({deferredSubquery})");
#pragma warning restore SQLIG10
            return db.Append($" AND Id IN ({ids}) AND Status = {trailingStatus}").Build();
        });

        testCase.Assert();
        db.AssertAotIntercepted();
    }
}

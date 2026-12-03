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
        var outId = db.Out<int>();
        var inOutTotal = db.InOut(12.34m, precision: 18, scale: 2);
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db.Append($"CALL CreateOrder({db.In("SKU-01", DbType.AnsiString, size: 32)}, {outId}, {inOutTotal})").Build();
            return result;
        });

        testCase.Assert();
        db.AssertAotIntercepted();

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
        var outGuidBytes = db.Out<Guid>(size: 16);
        var outGuidStr = db.Out<Guid>(size: 36);
        var outDateOnly = db.Out<DateOnly>();
        var outTimeOnly = db.Out<TimeOnly>();
        var outDto = db.Out<DateTimeOffset>();
        var outEnumStr = db.Out<ParameterTestFlags>(size: 64);
        var outEnumDecimal = db.Out<ParameterTestFlags>();
        var outObj = db.Out<object>(size: -1);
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
        var outId = db.Out<long>();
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
                "decimal" => db.Append($"SELECT {db.Out<decimal>()}").Build(),
                "string"  => db.Append($"SELECT {db.Out<string>()}").Build(),
                "binary"  => db.Append($"SELECT {db.Out<byte[]>()}").Build(),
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
        var okDec = sizedDb.Out<decimal>(precision: 18, scale: 4);
        var okStr = sizedDb.Out<string>(size: -1);
        var okBin = sizedDb.Out<byte[]>(size: 256);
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
        var outTotal = db.Out<int>();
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

    [SqlTest(nameof(IParametersTestSuite.ManualReturningIntoData))]
    public void Parameters_ManualReturningInto_RespectsDialectSupport(SqlTestCase testCase)
    {
        var db = CreateBuilder();
        var outId = db.Out<int>();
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
        var outCount = db.Out<int>();
        SqlQueryResult? result = null;

        testCase.Act(() =>
        {
            result = db
                .Append($"SELECT * FROM Users WHERE Active = {true}")
                .Append($" AND Id IN ({ids})")
                .Append($" AND Note = {note} AND Tag = {db.In("VIP", DbType.AnsiString, size: 16)} AND Count = {outCount}")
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
}

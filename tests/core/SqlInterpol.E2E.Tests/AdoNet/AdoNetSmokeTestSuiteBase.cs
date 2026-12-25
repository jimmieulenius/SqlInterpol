using System.Data.Common;
using System.Globalization;
using SqlInterpol.AdoNet;
using SqlInterpol.Configuration;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

/// <summary>
/// Live cross-engine ADO.NET smoke tests covering <c>ExecuteNonQueryAsync</c>, <c>ExecuteScalarAsync</c>,
/// <c>ExecuteReaderAsync</c>, explicit transactions, <c>OutputAwareDbDataReader</c>,
/// <c>SynthesizedOutputDbDataReader</c>, and non-null binary/temporal/GUID round-trips.
/// </summary>
public abstract class AdoNetSmokeTestSuiteBase
{
    protected abstract SqlFixtureBase Fixture { get; }
    protected abstract string SmokeItemsTableDdl { get; }
    protected abstract string BinaryTemporalTableDdl { get; }

    protected virtual void SetupStoredProcedures() { }
    protected virtual bool SupportsStoredProcedures => true;
    protected virtual bool SupportsInputOutputProcedures => true;
    protected virtual bool SupportsExecuteReaderProcedureOutputs => true;
    protected virtual bool SupportsNativeGuidParameter => true;
    protected virtual bool SupportsNativeDateOnlyTimeOnly => true;
    protected virtual bool SupportsDateTimeOffset => true;

    protected DbConnection GetLiveConnection() =>
        Fixture.Connection as DbConnection
        ?? throw new InvalidOperationException("Live E2E DbConnection is not initialized.");

    [Fact]
    public async Task AdoNet_AsyncExecution_NonQuery_Scalar_Reader_And_Transaction()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);

        var conn = GetLiveConnection();
        var db = conn.CreateSqlBuilder();
        db.Entity<SmokeItem>(out var s);

        var insert1 = db.Append($$"""
            INSERT INTO {{s}} ({{s.Id:col}}, {{s.Label:col}}, {{s.Amount:col}}, {{s.Note:col}})
            VALUES ({{1}}, {{"Alpha"}}, {{42.50m}}, {{(string?)null}})
            """).Build();

        Assert.Equal(1, await conn.ExecuteNonQueryAsync(insert1));

        // Explicit transaction rollback
        await using (var tx = await conn.BeginTransactionAsync())
        {
            var txDb = conn.CreateSqlBuilder();
            txDb.Entity<SmokeItem>(out var st);
            var rolledBackInsert = txDb.Append($$"""
                INSERT INTO {{st}} ({{st.Id:col}}, {{st.Label:col}}, {{st.Amount:col}}, {{st.Note:col}})
                VALUES ({{2}}, {{"RolledBack"}}, {{99.00m}}, {{"Temp"}})
                """).Build();

            Assert.Equal(1, await conn.ExecuteNonQueryAsync(rolledBackInsert, transaction: tx));
            await tx.RollbackAsync();
        }

        // ExecuteScalarAsync
        var countDb = conn.CreateSqlBuilder();
        countDb.Entity<SmokeItem>(out var sc);
        var rawCount = await conn.ExecuteScalarAsync(countDb.Append($$"""SELECT COUNT(*) FROM {{sc}}""").Build());
        Assert.Equal(1, Convert.ToInt32(rawCount, CultureInfo.InvariantCulture));

        // ExecuteReaderAsync
        var readDb = conn.CreateSqlBuilder();
        readDb.Entity<SmokeItem>(out var sr);
        var readQuery = readDb.Append($$"""
            SELECT {{sr.Id}}, {{sr.Label}}, {{sr.Amount}}, {{sr.Note}}
            FROM {{sr}}
            WHERE {{sr.Id}} = {{1}}
            """).Build();

        await using var reader = await conn.ExecuteReaderAsync(readQuery);
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture));
        Assert.Equal("Alpha", reader.GetString(1));
        Assert.Equal(42.50m, Convert.ToDecimal(reader.GetValue(2), CultureInfo.InvariantCulture));
        Assert.True(await reader.IsDBNullAsync(3));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task AdoNet_AsyncExecution_Outputs_OutputAwareReader_And_Returning()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);
        SetupStoredProcedures();

        var conn = GetLiveConnection();

        // 1. Live RETURNING via ExecuteScalarAsync + ExecuteReaderAsync (exercises SynthesizedOutputDbDataReader on Oracle)
        var probeDialect = conn.CreateSqlBuilder().Context.Dialect;
        if (probeDialect.SupportedFeatures.Contains(SqlFeature.Returning))
        {
            var scalarDb = conn.CreateSqlBuilder();
            scalarDb.Entity<SmokeItem>(out var s1);
            var item1 = new SmokeItem { Id = 10, Label = "FirstRet", Amount = 11.25m, Note = "S" };
#pragma warning disable SQLIG10
            var insertScalar = scalarDb.Append($$"""
                INSERT INTO {{s1}} {{item1}}
                RETURNING {{s1.Id}}
                """).Build();
#pragma warning restore SQLIG10

            var returnedId = await conn.ExecuteScalarAsync(insertScalar);
            Assert.Equal(10, Convert.ToInt32(returnedId, CultureInfo.InvariantCulture));

            var readerDb = conn.CreateSqlBuilder();
            readerDb.Entity<SmokeItem>(out var s2);
            var item2 = new SmokeItem { Id = 11, Label = "SecondRet", Amount = 22.75m, Note = "R" };
#pragma warning disable SQLIG10
            var insertReader = readerDb.Append($$"""
                INSERT INTO {{s2}} {{item2}}
                RETURNING {{s2.Id}}, {{s2.Label}}
                """).Build();
#pragma warning restore SQLIG10

            await using var retReader = await conn.ExecuteReaderAsync(insertReader);
            Assert.Equal(2, retReader.FieldCount);
            Assert.True(await retReader.ReadAsync());
            Assert.Equal(11, Convert.ToInt32(retReader.GetValue(0), CultureInfo.InvariantCulture));
            Assert.Equal("SecondRet", retReader.GetString(1));
            Assert.False(await retReader.ReadAsync());
        }

        // 2. Stored Procedure OUT / INOUT via ExecuteNonQueryAsync & OutputAwareDbDataReader (ExecuteReaderAsync)
        if (!SupportsStoredProcedures)
        {
            var errDb = conn.CreateSqlBuilder();
            var outS = errDb.ParameterOut<string>(size: 50);
            var outT = errDb.ParameterOut<decimal>(precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                errDb.Append($"CALL get_order_summary({1}, {outS}, {outT})").Build());
            return;
        }

        var outDb = conn.CreateSqlBuilder();
        var outStatus = outDb.ParameterOut<string>(size: 50);
        var outTotal = outDb.ParameterOut<decimal>(precision: 18, scale: 2);
        var callOut = outDb.Append($"CALL get_order_summary({1}, {outStatus}, {outTotal})").Build();

        await conn.ExecuteNonQueryAsync(callOut);
        Assert.Equal("Shipped", outStatus.Value);
        Assert.Equal(149.95m, outTotal.Value);

        if (SupportsExecuteReaderProcedureOutputs)
        {
            var rOutDb = conn.CreateSqlBuilder();
            var rStatus = rOutDb.ParameterOut<string>(size: 50);
            var rTotal = rOutDb.ParameterOut<decimal>(precision: 18, scale: 2);
            var rCallOut = rOutDb.Append($"CALL get_order_summary({1}, {rStatus}, {rTotal})").Build();

            await using (var reader = await conn.ExecuteReaderAsync(rCallOut))
            {
                while (await reader.ReadAsync()) { }
            }

            Assert.Equal("Shipped", rStatus.Value);
            Assert.Equal(149.95m, rTotal.Value);
        }

        if (SupportsInputOutputProcedures)
        {
            var inOutDb = conn.CreateSqlBuilder();
            var inOutTotal = inOutDb.ParameterInOut(100.00m, precision: 18, scale: 2);
            var callInOut = inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build();

            await conn.ExecuteNonQueryAsync(callInOut);
            Assert.Equal(85.00m, inOutTotal.Value);
        }
        else
        {
            var inOutDb = conn.CreateSqlBuilder();
            var inOutTotal = inOutDb.ParameterInOut(100.00m, precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build());
        }
    }

    [Fact]
    public async Task AdoNet_Binary_And_Temporal_Guid_RoundTrip()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(BinaryTemporalTableDdl);

        var conn = GetLiveConnection();
        var expectedBytes = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF, 0x01, 0x23, 0x45, 0x67 };
        var expectedGuid = Guid.Parse("7f4c9a12-3b8d-4e56-9a10-2c3d4e5f6a7b");
        var expectedUtc = new DateTime(2026, 6, 15, 14, 30, 45, DateTimeKind.Utc);
        var expectedDate = new DateOnly(2026, 6, 15);
        var expectedTime = new TimeOnly(14, 30, 45);
        var expectedDto = new DateTimeOffset(2026, 6, 15, 14, 30, 45, TimeSpan.Zero);

        var db = conn.CreateSqlBuilder();
        db.Entity<SmokePayload>(out var sp);

        object guidParam = SupportsNativeGuidParameter ? (object)expectedGuid : expectedGuid.ToByteArray();
        object dateParam = SupportsNativeDateOnlyTimeOnly ? (object)expectedDate : expectedDate.ToDateTime(TimeOnly.MinValue);
        object timeParam = SupportsNativeDateOnlyTimeOnly ? (object)expectedTime : expectedTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        object dtoParam = SupportsDateTimeOffset ? (object)expectedDto : expectedUtc;

        var insert = db.Append($$"""
            INSERT INTO {{sp}} ({{sp.Id:col}}, {{sp.Payload:col}}, {{sp.CorrelationId:col}}, {{sp.CreatedUtc:col}}, {{sp.EventDate:col}}, {{sp.EventTime:col}}, {{sp.RecordedAt:col}})
            VALUES ({{1}}, {{expectedBytes}}, {{guidParam}}, {{expectedUtc}}, {{dateParam}}, {{timeParam}}, {{dtoParam}})
            """).Build();

        Assert.Equal(1, await conn.ExecuteNonQueryAsync(insert));

        var selDb = conn.CreateSqlBuilder();
        selDb.Entity<SmokePayload>(out var sps);
        var select = selDb.Append($$"""
            SELECT {{sps.Payload}}, {{sps.CorrelationId}}, {{sps.CreatedUtc}}, {{sps.EventDate}}, {{sps.EventTime}}, {{sps.RecordedAt}}
            FROM {{sps}}
            WHERE {{sps.Id}} = {{1}}
            """).Build();

        await using var reader = await conn.ExecuteReaderAsync(select);
        Assert.True(await reader.ReadAsync());

        Assert.Equal(expectedBytes, (byte[])reader.GetValue(0));

        var rawGuid = reader.GetValue(1);
        var actualGuid = rawGuid switch
        {
            Guid g => g,
            byte[] b => new Guid(b),
            string s => Guid.Parse(s),
            _ => throw new InvalidOperationException($"Unexpected GUID provider value: {rawGuid.GetType().Name}")
        };
        Assert.Equal(expectedGuid, actualGuid);

        var rawUtc = reader.GetValue(2);
        var actualUtc = rawUtc is string sUtc
            ? DateTime.Parse(sUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            : Convert.ToDateTime(rawUtc, CultureInfo.InvariantCulture);
        Assert.Equal(expectedUtc.Date, actualUtc.Date);
        Assert.Equal(expectedUtc.Hour, actualUtc.Hour);
        Assert.Equal(expectedUtc.Minute, actualUtc.Minute);
        Assert.Equal(expectedUtc.Second, actualUtc.Second);

        var rawDate = reader.GetValue(3);
        var actualDate = rawDate switch
        {
            DateOnly d => d,
            DateTime dt => DateOnly.FromDateTime(dt),
            string s => DateOnly.Parse(s[..10], CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Unexpected Date provider value: {rawDate.GetType().Name}")
        };
        Assert.Equal(expectedDate, actualDate);

        var rawTime = reader.GetValue(4);
        var actualTime = rawTime switch
        {
            TimeOnly t => t,
            TimeSpan ts => TimeOnly.FromTimeSpan(ts),
            DateTime dt => TimeOnly.FromDateTime(dt),
            string s => TimeOnly.Parse(s, CultureInfo.InvariantCulture),
            _ => throw new InvalidOperationException($"Unexpected Time provider value: {rawTime.GetType().Name}")
        };
        Assert.Equal(expectedTime, actualTime);

        var rawDto = reader.GetValue(5);
        var actualDto = rawDto switch
        {
            DateTimeOffset dto => dto.ToUniversalTime(),
            DateTime dt => new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc)),
            string s => DateTimeOffset.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime(),
            _ => throw new InvalidOperationException($"Unexpected DateTimeOffset provider value: {rawDto.GetType().Name}")
        };
        Assert.Equal(expectedDto, actualDto);
    }
}

using System.Data;
using System.Data.Common;
using Dapper;
using SqlInterpol.Dapper;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests;

public abstract class DapperE2ETestSuiteBase
{
    protected abstract SqlFixtureBase Fixture { get; }
    protected abstract string SmokeItemsTableDdl { get; }

    protected virtual void SetupStoredProcedures() { }
    protected virtual bool SupportsStoredProcedures => true;
    protected virtual bool SupportsInputOutputProcedures => true;

    protected DbConnection GetLiveConnection() =>
        Fixture.Connection as DbConnection
        ?? throw new InvalidOperationException("Live E2E DbConnection is not initialized.");

    [Fact]
    public async Task Dapper_Execute_Query_CollectionIn_Scalar_And_Transaction_RoundTrip()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);
        SqlInterpolDapperExtensions.MapSqlEntity<SmokeItem>();

        var conn = GetLiveConnection();
        var db = conn.CreateSqlBuilder();
        db.Entity<SmokeItem>(out var s);

        var insertQuery = db.Append($$"""
            INSERT INTO {{s}} ({{s.Id:col}}, {{s.Label:col}}, {{s.Amount:col}}, {{s.Note:col}})
            VALUES ({{1}}, {{db.Parameter("DapperItem", DbType.String, size: 100)}}, {{75.50m}}, {{(string?)null}})
            """).Build();

        Assert.Equal(1, await conn.ExecuteAsync(insertQuery));

        // Explicit transaction: verify uncommitted visibility inside tx, then rollback
        await using (var tx = await conn.BeginTransactionAsync())
        {
            var txDb = conn.CreateSqlBuilder();
            txDb.Entity<SmokeItem>(out var st);
            var rolledBack = txDb.Append($$"""
                INSERT INTO {{st}} ({{st.Id:col}}, {{st.Label:col}}, {{st.Amount:col}}, {{st.Note:col}})
                VALUES ({{2}}, {{"DapperRolledBack"}}, {{19.99m}}, {{"Undo"}})
                """).Build();

            Assert.Equal(1, await conn.ExecuteAsync(rolledBack, transaction: tx));

            var txReadDb = conn.CreateSqlBuilder();
            txReadDb.Entity<SmokeItem>(out var str);
            var txRead = txReadDb.Append($$"""
                SELECT {{str.Id}}, {{str.Label}}, {{str.Amount}}, {{str.Note}}
                FROM {{str}}
                WHERE {{str.Id}} = {{2}}
                """).Build();

            var pending = await conn.QuerySingleAsync<SmokeItem>(txRead, transaction: tx);
            Assert.Equal("DapperRolledBack", pending.Label);

            await tx.RollbackAsync();
        }

        // Insert a second committed row (Id = 3) to exercise multi-item IN collection expansion
        var db3 = conn.CreateSqlBuilder();
        db3.Entity<SmokeItem>(out var s3);
        var insertThird = db3.Append($$"""
            INSERT INTO {{s3}} ({{s3.Id:col}}, {{s3.Label:col}}, {{s3.Amount:col}}, {{s3.Note:col}})
            VALUES ({{3}}, {{"DapperThird"}}, {{10.25m}}, {{"Ok"}})
            """).Build();
        Assert.True(db3.LastBuildWasAotIntercepted);
        Assert.Equal(1, await conn.ExecuteAsync(insertThird));

        var selectDb = conn.CreateSqlBuilder();
        selectDb.Entity<SmokeItem>(out var ss);
        var selectQuery = selectDb.Append($$"""
            SELECT {{ss.Id}}, {{ss.Label}}, {{ss.Amount}}, {{ss.Note}}
            FROM {{ss}}
            WHERE {{ss.Id}} = {{1}}
            """).Build();
        Assert.True(selectDb.LastBuildWasAotIntercepted);

        var items = (await conn.QueryAsync<SmokeItem>(selectQuery)).ToList();
        Assert.Single(items);
        Assert.Equal(1, items[0].Id);
        Assert.Equal("DapperItem", items[0].Label);
        Assert.Equal(75.50m, items[0].Amount);
        Assert.Null(items[0].Note);

        // Collection IN expansion (via SqlQueryDynamicParameters and raw Dapper ToDynamicParameters)
        int[] filterIds = [1, 2, 3];
        var inDb = conn.CreateSqlBuilder();
        inDb.Entity<SmokeItem>(out var si);
        var inQuery = inDb.Append($$"""
            SELECT {{si.Id}}, {{si.Label}}, {{si.Amount}}, {{si.Note}}
            FROM {{si}}
            WHERE {{si.Id}} IN ({{filterIds}})
            ORDER BY {{si.Id}}
            """).Build();

        var inItems = (await conn.QueryAsync<SmokeItem>(inQuery)).ToList();
        Assert.Equal([1, 3], inItems.Select(x => x.Id).ToArray());

        var rawDapperItems = (await SqlMapper.QueryAsync<SmokeItem>(conn, inQuery.Sql, inQuery.ToDynamicParameters())).ToList();
        Assert.Equal([1, 3], rawDapperItems.Select(x => x.Id).ToArray());

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var countDb = conn.CreateSqlBuilder();
        countDb.Entity<SmokeItem>(out var sc);
        var countQuery = countDb.Append($$"""SELECT COUNT(*) FROM {{sc}}""").Build();
        Assert.Empty(countQuery.Parameters);

        var count = await conn.ExecuteScalarAsync<int>(countQuery, cancellationToken: cts.Token);
        Assert.Equal(2, count);

        var tokenItems = (await conn.QueryAsync<SmokeItem>(selectQuery, cancellationToken: cts.Token)).ToList();
        Assert.Single(tokenItems);

        using var preCanceled = new CancellationTokenSource();
        preCanceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            conn.QueryAsync<SmokeItem>(selectQuery, cancellationToken: preCanceled.Token));
    }

    [Fact]
    public async Task Dapper_StoredProcedure_Outputs_And_InputOutput()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);
        SetupStoredProcedures();

        var conn = GetLiveConnection();

        if (!SupportsStoredProcedures)
        {
            var errDb = conn.CreateSqlBuilder();
            var outS = errDb.ParameterOut<string>(size: 50);
            var outT = errDb.ParameterOut<decimal>(precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                errDb.Append($"CALL get_order_summary({1}, {outS}, {outT})").Build());
            return;
        }

        // OUT parameters
        var outDb = conn.CreateSqlBuilder();
        var outStatus = outDb.ParameterOut<string>(size: 50);
        var outTotal = outDb.ParameterOut<decimal>(precision: 18, scale: 2);
        var callOut = outDb.Append($"CALL get_order_summary({1}, {outStatus}, {outTotal})").Build();

        await conn.ExecuteAsync(callOut);
        Assert.Equal("Shipped", outStatus.Value);
        Assert.Equal(149.95m, outTotal.Value);

        // INOUT parameter
        if (SupportsInputOutputProcedures)
        {
            var inOutDb = conn.CreateSqlBuilder();
            var inOutTotal = inOutDb.ParameterInOut(100.00m, precision: 18, scale: 2);
            var callInOut = inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build();

            await conn.ExecuteAsync(callInOut);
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
}

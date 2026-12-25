using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using SqlInterpol.EFCore;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests;

public abstract class EFCoreE2ETestSuiteBase
{
    protected abstract SqlFixtureBase Fixture { get; }
    protected abstract string SmokeItemsTableDdl { get; }
    protected abstract SmokeDbContext CreateDbContext();

    protected virtual void SetupStoredProcedures() { }
    protected virtual bool SupportsStoredProcedures => true;
    protected virtual bool SupportsInputOutputProcedures => true;

    protected DbConnection GetLiveConnection() =>
        Fixture.Connection as DbConnection
        ?? throw new InvalidOperationException("Live E2E DbConnection is not initialized.");

    [Fact]
    public async Task EFCore_FromSql_SqlQuery_ExecuteSql_CollectionIn_And_Transaction_RoundTrip()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);

        await using var context = CreateDbContext();

        // 1. Auto-detect dialect from EF Core provider + AOT-intercepted ExecuteSqlAsync insert
        var db = context.CreateSqlBuilder();
        db.Entity<SmokeItem>(out var s);

        var insertQuery = db.Append($$"""
            INSERT INTO {{s}} ({{s.Id:col}}, {{s.Label:col}}, {{s.Amount:col}}, {{s.Note:col}})
            VALUES ({{1}}, {{"EfItem"}}, {{123.45m}}, {{(string?)null}})
            """).Build();
        Assert.True(db.LastBuildWasAotIntercepted);
        Assert.Equal(1, await context.ExecuteSqlAsync(insertQuery));

        // 2. Ambient EF Core transaction: enlist ExecuteSqlAsync, FromSql, and SqlQuery, then rollback
        await using (var tx = await context.Database.BeginTransactionAsync())
        {
            var txDb = context.CreateSqlBuilder();
            txDb.Entity<SmokeItem>(out var st);
            var rolledBack = txDb.Append($$"""
                INSERT INTO {{st}} ({{st.Id:col}}, {{st.Label:col}}, {{st.Amount:col}}, {{st.Note:col}})
                VALUES ({{2}}, {{"EfRolledBack"}}, {{9.99m}}, {{"Undo"}})
                """).Build();

            Assert.Equal(1, await context.ExecuteSqlAsync(rolledBack));

            var txEntityDb = context.CreateSqlBuilder();
            txEntityDb.Entity<SmokeItem>(out var ste);
            var txFromSql = txEntityDb.Append($$"""
                SELECT {{ste.Id}}, {{ste.Label}}, {{ste.Amount}}, {{ste.Note}}
                FROM {{ste}}
                WHERE {{ste.Id}} = {{2}}
                """).Build();

            var pendingEntity = await context.FromSql<SmokeItem>(txFromSql).AsNoTracking().SingleAsync();
            Assert.Equal("EfRolledBack", pendingEntity.Label);

            var txDtoDb = context.CreateSqlBuilder();
            txDtoDb.Entity<SmokeItem>(out var std);
            var txDtoSql = txDtoDb.Append($$"""
                SELECT {{std.Id}}, {{std.Label}}
                FROM {{std}}
                WHERE {{std.Id}} = {{2}}
                """).Build();

            var pendingDto = await context.SqlQuery<SmokeItemSummary>(txDtoSql).SingleAsync();
            Assert.Equal("EfRolledBack", pendingDto.Label);

            await tx.RollbackAsync();
        }

        // 3. Insert second committed row (Id = 3)
        var db3 = context.CreateSqlBuilder();
        db3.Entity<SmokeItem>(out var s3);
        var insertThird = db3.Append($$"""
            INSERT INTO {{s3}} ({{s3.Id:col}}, {{s3.Label:col}}, {{s3.Amount:col}}, {{s3.Note:col}})
            VALUES ({{3}}, {{"EfThird"}}, {{10.25m}}, {{"Ok"}})
            """).Build();
        Assert.Equal(1, await context.ExecuteSqlAsync(insertThird));

        // 4. Tracked FromSql<SmokeItem>
        var entityDb = context.CreateSqlBuilder();
        entityDb.Entity<SmokeItem>(out var se);
        var fromSqlQuery = entityDb.Append($$"""
            SELECT {{se.Id}}, {{se.Label}}, {{se.Amount}}, {{se.Note}}
            FROM {{se}}
            WHERE {{se.Id}} = {{1}}
            """).Build();
        Assert.True(entityDb.LastBuildWasAotIntercepted);

        var tracked = await context.FromSql<SmokeItem>(fromSqlQuery).SingleAsync();
        Assert.Equal(1, tracked.Id);
        Assert.Equal("EfItem", tracked.Label);
        Assert.Equal(123.45m, tracked.Amount);
        Assert.Null(tracked.Note);
        Assert.Equal(EntityState.Unchanged, context.Entry(tracked).State);

        // 5. Collection IN expansion across FromSql<SmokeItem> (verifying Id = 2 stayed rolled back)
        int[] filterIds = [1, 2, 3];
        var inDb = context.CreateSqlBuilder();
        inDb.Entity<SmokeItem>(out var si);
        var inQuery = inDb.Append($$"""
            SELECT {{si.Id}}, {{si.Label}}, {{si.Amount}}, {{si.Note}}
            FROM {{si}}
            WHERE {{si.Id}} IN ({{filterIds}})
            """).Build();

        var inItems = (await context.FromSql<SmokeItem>(inQuery).AsNoTracking().ToListAsync())
            .OrderBy(x => x.Id)
            .ToList();
        Assert.Equal([1, 3], inItems.Select(x => x.Id).ToArray());

        // 6. Unmapped DTO SqlQuery<SmokeItemSummary>
        var dtoDb = context.CreateSqlBuilder();
        dtoDb.Entity<SmokeItem>(out var sd);
        var dtoQuery = dtoDb.Append($$"""
            SELECT {{sd.Id}}, {{sd.Label}}
            FROM {{sd}}
            WHERE {{sd.Id}} = {{1}}
            """).Build();

        var summaries = await context.SqlQuery<SmokeItemSummary>(dtoQuery).ToListAsync();
        Assert.Single(summaries);
        Assert.Equal(1, summaries[0].Id);
        Assert.Equal("EfItem", summaries[0].Label);

        // 7. Unmapped scalar SqlQuery<int> + CancellationToken forwarding
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var scalarDb = context.CreateSqlBuilder();
        scalarDb.Entity<SmokeItem>(out var sc);
        var scalarQuery = scalarDb.Append($$"""
            SELECT {{sc.Id}}
            FROM {{sc}}
            WHERE {{sc.Id}} = {{1}}
            """).Build();
        Assert.True(scalarDb.LastBuildWasAotIntercepted);

        var scalarValues = await context.SqlQuery<int>(scalarQuery).ToListAsync(cts.Token);
        Assert.Equal([1], scalarValues);

        var noopUpdateDb = context.CreateSqlBuilder();
        noopUpdateDb.Entity<SmokeItem>(out var su);
        var noopUpdate = noopUpdateDb.Append($$"""
            UPDATE {{su}}
            SET {{su.Note:col}} = {{(string?)null}}
            WHERE {{su.Id}} = {{1}}
            """).Build();
        Assert.Equal(1, await context.ExecuteSqlAsync(noopUpdate, cancellationToken: cts.Token));
    }

    [Fact]
    public async Task EFCore_ExecuteSqlAsync_StoredProcedure_Outputs_And_InputOutput()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);
        SetupStoredProcedures();

        await using var context = CreateDbContext();

        if (!SupportsStoredProcedures)
        {
            var errDb = context.CreateSqlBuilder();
            var outS = errDb.ParameterOut<string>(size: 50);
            var outT = errDb.ParameterOut<decimal>(precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                errDb.Append($"CALL get_order_summary({1}, {outS}, {outT})").Build());
            return;
        }

        // 1. OUT parameters without an ambient transaction (also exercises closed-connection auto-open on MySQL)
        var outDb = context.CreateSqlBuilder();
        var outStatus = outDb.ParameterOut<string>(size: 50);
        var outTotal = outDb.ParameterOut<decimal>(precision: 18, scale: 2);
        var callOut = outDb.Append($"CALL get_order_summary({1}, {outStatus}, {outTotal})").Build();

        await context.ExecuteSqlAsync(callOut);
        Assert.Equal("Shipped", outStatus.Value);
        Assert.Equal(149.95m, outTotal.Value);

        // 2. OUT parameters enlisted inside an active ambient EF Core transaction
        await using (var tx = await context.Database.BeginTransactionAsync())
        {
            var txOutDb = context.CreateSqlBuilder();
            var txOutStatus = txOutDb.ParameterOut<string>(size: 50);
            var txOutTotal = txOutDb.ParameterOut<decimal>(precision: 18, scale: 2);
            var txCallOut = txOutDb.Append($"CALL get_order_summary({1}, {txOutStatus}, {txOutTotal})").Build();

            await context.ExecuteSqlAsync(txCallOut);
            Assert.Equal("Shipped", txOutStatus.Value);
            Assert.Equal(149.95m, txOutTotal.Value);

            await tx.RollbackAsync();
        }

        // 3. INOUT parameter
        if (SupportsInputOutputProcedures)
        {
            var inOutDb = context.CreateSqlBuilder();
            var inOutTotal = inOutDb.ParameterInOut(100.00m, precision: 18, scale: 2);
            var callInOut = inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build();

            await context.ExecuteSqlAsync(callInOut);
            Assert.Equal(85.00m, inOutTotal.Value);
        }
        else
        {
            var inOutDb = context.CreateSqlBuilder();
            var inOutTotal = inOutDb.ParameterInOut(100.00m, precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build());
        }
    }
}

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
    protected virtual bool RequiresExplicitEfConnectionOpen => false;

    protected DbConnection GetLiveConnection() =>
        Fixture.Connection as DbConnection
        ?? throw new InvalidOperationException("Live E2E DbConnection is not initialized.");

    [Fact]
    public async Task EFCore_FromSql_SqlQuery_ExecuteSql_And_Transaction_RoundTrip()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);

        await using var context = CreateDbContext();
        if (RequiresExplicitEfConnectionOpen)
        {
            await context.Database.OpenConnectionAsync();
        }

        // 1. Auto-detect dialect from EF Core provider + ExecuteSqlAsync insert
        var db = context.CreateSqlBuilder();
        db.Entity<SmokeItem>(out var s);

        var insertQuery = db.Append($$"""
            INSERT INTO {{s}} ({{s.Id:col}}, {{s.Label:col}}, {{s.Amount:col}}, {{s.Note:col}})
            VALUES ({{1}}, {{"EfItem"}}, {{123.45m}}, {{(string?)null}})
            """).Build();

        Assert.Equal(1, await context.ExecuteSqlAsync(insertQuery));

        // 2. Ambient EF Core transaction rollback
        await using (var tx = await context.Database.BeginTransactionAsync())
        {
            var txDb = context.CreateSqlBuilder();
            txDb.Entity<SmokeItem>(out var st);
            var rolledBack = txDb.Append($$"""
                INSERT INTO {{st}} ({{st.Id:col}}, {{st.Label:col}}, {{st.Amount:col}}, {{st.Note:col}})
                VALUES ({{2}}, {{"EfRolledBack"}}, {{9.99m}}, {{"Undo"}})
                """).Build();

            Assert.Equal(1, await context.ExecuteSqlAsync(rolledBack));
            await tx.RollbackAsync();
        }

        // 3. Tracked FromSql<SmokeItem>
        var entityDb = context.CreateSqlBuilder();
        entityDb.Entity<SmokeItem>(out var se);
        var fromSqlQuery = entityDb.Append($$"""
            SELECT {{se.Id}}, {{se.Label}}, {{se.Amount}}, {{se.Note}}
            FROM {{se}}
            WHERE {{se.Id}} = {{1}}
            """).Build();

        var tracked = await context.FromSql<SmokeItem>(fromSqlQuery).SingleAsync();
        Assert.Equal(1, tracked.Id);
        Assert.Equal("EfItem", tracked.Label);
        Assert.Equal(123.45m, tracked.Amount);
        Assert.Null(tracked.Note);
        Assert.Equal(EntityState.Unchanged, context.Entry(tracked).State);

        // 4. Unmapped DTO SqlQuery<SmokeItemSummary>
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
    }

    [Fact]
    public async Task EFCore_ExecuteSqlAsync_StoredProcedure_Outputs_And_InputOutput()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);
        SetupStoredProcedures();

        await using var context = CreateDbContext();
        if (RequiresExplicitEfConnectionOpen)
        {
            await context.Database.OpenConnectionAsync();
        }

        if (!SupportsStoredProcedures)
        {
            var errDb = context.CreateSqlBuilder();
            var outS = errDb.Out<string>(size: 50);
            var outT = errDb.Out<decimal>(precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                errDb.Append($"CALL get_order_summary({1}, {outS}, {outT})").Build());
            return;
        }

        // OUT parameters
        var outDb = context.CreateSqlBuilder();
        var outStatus = outDb.Out<string>(size: 50);
        var outTotal = outDb.Out<decimal>(precision: 18, scale: 2);
        var callOut = outDb.Append($"CALL get_order_summary({1}, {outStatus}, {outTotal})").Build();

        await context.ExecuteSqlAsync(callOut);
        Assert.Equal("Shipped", outStatus.Value);
        Assert.Equal(149.95m, outTotal.Value);

        // INOUT parameter
        if (SupportsInputOutputProcedures)
        {
            var inOutDb = context.CreateSqlBuilder();
            var inOutTotal = inOutDb.InOut(100.00m, precision: 18, scale: 2);
            var callInOut = inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build();

            await context.ExecuteSqlAsync(callInOut);
            Assert.Equal(85.00m, inOutTotal.Value);
        }
        else
        {
            var inOutDb = context.CreateSqlBuilder();
            var inOutTotal = inOutDb.InOut(100.00m, precision: 18, scale: 2);
            Assert.Throws<SqlDialectException>(() =>
                inOutDb.Append($"CALL apply_discount({1}, {inOutTotal})").Build());
        }
    }
}

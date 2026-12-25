using SqlInterpol.AdoNet;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
[Collection("Oracle E2E")]
public sealed class OracleAdoNetSmokeTests(OracleFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsNativeGuidParameter => false;
    protected override bool SupportsNativeDateOnlyTimeOnly => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Oracle.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.Oracle.BinaryTemporalTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Oracle.SetupStoredProcedures(fixture);

    [Fact]
    public async Task Oracle_ManualReturningInto_PopulatesOutputHandle()
    {
        Fixture.ResetDatabase();
        Fixture.ExecuteSetupSql(SmokeItemsTableDdl);

        var conn = GetLiveConnection();

        // Sync ExecuteNonQuery with manual RETURNING ... INTO
        var syncDb = conn.CreateSqlBuilder();
        syncDb.Entity<SmokeItem>(out var s1);
        var outSyncId = syncDb.ParameterOut<int>();
#pragma warning disable SQLIG10
        var syncInsert = syncDb.Append($$"""
            INSERT INTO {{s1}} ({{s1.Id:col}}, {{s1.Label:col}}, {{s1.Amount:col}}, {{s1.Note:col}})
            VALUES ({{21}}, {{"ManualSync"}}, {{55.00m}}, {{(string?)null}})
            RETURNING {{s1.Id}} INTO {{outSyncId}}
            """).Build();
#pragma warning restore SQLIG10

        Assert.Equal(1, conn.ExecuteNonQuery(syncInsert));
        Assert.Equal(21, outSyncId.Value);

        // Async ExecuteNonQueryAsync with manual RETURNING ... INTO
        var asyncDb = conn.CreateSqlBuilder();
        asyncDb.Entity<SmokeItem>(out var s2);
        var outAsyncId = asyncDb.ParameterOut<int>();
#pragma warning disable SQLIG10
        var asyncInsert = asyncDb.Append($$"""
            INSERT INTO {{s2}} ({{s2.Id:col}}, {{s2.Label:col}}, {{s2.Amount:col}}, {{s2.Note:col}})
            VALUES ({{22}}, {{"ManualAsync"}}, {{66.00m}}, {{"Ok"}})
            RETURNING {{s2.Id}} INTO {{outAsyncId}}
            """).Build();
#pragma warning restore SQLIG10

        Assert.Equal(1, await conn.ExecuteNonQueryAsync(asyncInsert));
        Assert.Equal(22, outAsyncId.Value);
    }
}

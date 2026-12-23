using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
public sealed class SqLiteEFCoreE2ETests(SqLiteFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<SqLiteFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsStoredProcedures => false;
    protected override bool SupportsInputOutputProcedures => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqLite.SmokeItemsTable;

    protected override SmokeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseSqlite((SqliteConnection)GetLiveConnection())
            .Options;
        return new SmokeDbContext(options);
    }
}

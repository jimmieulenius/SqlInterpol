using FirebirdSql.Data.FirebirdClient;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
public sealed class FirebirdEFCoreE2ETests(FirebirdFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<FirebirdFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsInputOutputProcedures => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Firebird.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Firebird.SetupStoredProcedures(fixture);

    protected override SmokeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseFirebird((FbConnection)GetLiveConnection())
            .Options;
        return new SmokeDbContext(options);
    }
}

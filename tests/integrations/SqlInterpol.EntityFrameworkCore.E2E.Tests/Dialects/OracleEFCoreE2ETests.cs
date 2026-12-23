using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
public sealed class OracleEFCoreE2ETests(OracleFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<OracleFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Oracle.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Oracle.SetupStoredProcedures(fixture);

    protected override SmokeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseOracle((OracleConnection)GetLiveConnection(), o => o.CommandTimeout(60))
            .Options;
        return new SmokeDbContext(options);
    }
}

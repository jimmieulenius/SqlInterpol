using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
public sealed class SqlServerEFCoreE2ETests(SqlServerFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<SqlServerFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqlServer.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.SqlServer.SetupStoredProcedures(fixture);

    protected override SmokeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseSqlServer((SqlConnection)GetLiveConnection())
            .Options;
        return new SmokeDbContext(options);
    }
}

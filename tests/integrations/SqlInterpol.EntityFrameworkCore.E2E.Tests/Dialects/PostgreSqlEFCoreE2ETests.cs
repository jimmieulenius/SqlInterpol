using Microsoft.EntityFrameworkCore;
using Npgsql;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
public sealed class PostgreSqlEFCoreE2ETests(PostgreSqlFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<PostgreSqlFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.PostgreSql.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.PostgreSql.SetupStoredProcedures(fixture);

    protected override SmokeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseNpgsql((NpgsqlConnection)GetLiveConnection())
            .Options;
        return new SmokeDbContext(options);
    }
}

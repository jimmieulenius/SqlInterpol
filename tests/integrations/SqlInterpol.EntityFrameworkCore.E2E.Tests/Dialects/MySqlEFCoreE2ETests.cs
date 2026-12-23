using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using SqlInterpol.Dialects;
using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.EntityFrameworkCore.E2E.Tests.Dialects;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
public sealed class MySqlEFCoreE2ETests(MySqlFixture fixture)
    : EFCoreE2ETestSuiteBase, IClassFixture<MySqlFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool RequiresExplicitEfConnectionOpen => true;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.MySql.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.MySql.SetupStoredProcedures(fixture);

    protected override SmokeDbContext CreateDbContext()
    {
        var cs = SqlFixtureConfig.GetConnectionString(SqlDialectKind.MySql);
        var options = new DbContextOptionsBuilder<SmokeDbContext>()
            .UseMySQL(cs)
            .Options;
        return new SmokeDbContext(options);
    }
}

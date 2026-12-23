using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
public sealed class MySqlDapperE2ETests(MySqlFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<MySqlFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.MySql.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.MySql.SetupStoredProcedures(fixture);
}

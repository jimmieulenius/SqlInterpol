using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
public sealed class PostgreSqlDapperE2ETests(PostgreSqlFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<PostgreSqlFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.PostgreSql.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.PostgreSql.SetupStoredProcedures(fixture);
}

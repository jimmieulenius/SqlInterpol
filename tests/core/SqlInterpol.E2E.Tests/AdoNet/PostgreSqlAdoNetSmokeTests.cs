using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "PostgreSQL")]
[Trait("Category", "E2E")]
[Collection("PostgreSQL E2E")]
public sealed class PostgreSqlAdoNetSmokeTests(PostgreSqlFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.PostgreSql.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.PostgreSql.BinaryTemporalTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.PostgreSql.SetupStoredProcedures(fixture);
}

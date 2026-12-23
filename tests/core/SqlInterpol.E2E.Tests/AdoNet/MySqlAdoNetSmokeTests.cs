using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "MySql")]
[Trait("Category", "E2E")]
[Collection("MySql E2E")]
public sealed class MySqlAdoNetSmokeTests(MySqlFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.MySql.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.MySql.BinaryTemporalTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.MySql.SetupStoredProcedures(fixture);
}

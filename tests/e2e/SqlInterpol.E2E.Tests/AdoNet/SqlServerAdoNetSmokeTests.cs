using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "SqlServer")]
[Trait("Category", "E2E")]
[Collection("SqlServer E2E")]
public sealed class SqlServerAdoNetSmokeTests(SqlServerFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqlServer.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.SqlServer.BinaryTemporalTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.SqlServer.SetupStoredProcedures(fixture);
}

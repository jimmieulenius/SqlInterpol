using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "Oracle")]
[Trait("Category", "E2E")]
public sealed class OracleDapperE2ETests(OracleFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<OracleFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Oracle.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Oracle.SetupStoredProcedures(fixture);
}

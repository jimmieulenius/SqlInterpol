using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.Dapper.E2E.Tests.Dialects;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
public sealed class FirebirdDapperE2ETests(FirebirdFixture fixture)
    : DapperE2ETestSuiteBase, IClassFixture<FirebirdFixture>
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsInputOutputProcedures => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Firebird.SmokeItemsTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Firebird.SetupStoredProcedures(fixture);
}

using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "Firebird")]
[Trait("Category", "E2E")]
[Collection("Firebird E2E")]
public sealed class FirebirdAdoNetSmokeTests(FirebirdFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsInputOutputProcedures => false;
    protected override bool SupportsExecuteReaderProcedureOutputs => false;
    protected override bool SupportsNativeDateOnlyTimeOnly => false;
    protected override bool SupportsDateTimeOffset => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.Firebird.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.Firebird.BinaryTemporalTable;
    protected override void SetupStoredProcedures() => SmokeDialectSchemas.Firebird.SetupStoredProcedures(fixture);
}

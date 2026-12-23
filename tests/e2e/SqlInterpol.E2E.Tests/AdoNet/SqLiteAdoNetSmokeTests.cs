using SqlInterpol.E2E.Tests.Shared;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using SqlInterpol.E2E.Tests.Shared.Smoke;
using Xunit;

namespace SqlInterpol.E2E.Tests.AdoNet;

[Trait("Category", "SqLite")]
[Trait("Category", "E2E")]
[Collection("SQLite E2E")]
public sealed class SqLiteAdoNetSmokeTests(SqLiteFixture fixture) : AdoNetSmokeTestSuiteBase
{
    protected override SqlFixtureBase Fixture => fixture;
    protected override bool SupportsStoredProcedures => false;
    protected override bool SupportsInputOutputProcedures => false;
    protected override bool SupportsExecuteReaderProcedureOutputs => false;
    protected override string SmokeItemsTableDdl => SmokeDialectSchemas.SqLite.SmokeItemsTable;
    protected override string BinaryTemporalTableDdl => SmokeDialectSchemas.SqLite.BinaryTemporalTable;
}

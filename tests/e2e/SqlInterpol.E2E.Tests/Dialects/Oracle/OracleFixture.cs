using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Oracle;

[CollectionDefinition("Oracle E2E", DisableParallelization = true)]
public sealed class OracleCollection : ICollectionFixture<OracleFixture>;
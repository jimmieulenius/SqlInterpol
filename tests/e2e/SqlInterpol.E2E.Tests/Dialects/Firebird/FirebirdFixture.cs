using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.Firebird;

[CollectionDefinition("Firebird E2E", DisableParallelization = true)]
public sealed class FirebirdCollection : ICollectionFixture<FirebirdFixture>;
using SqlInterpol.E2E.Tests.Shared.Fixtures;
using Xunit;

namespace SqlInterpol.E2E.Tests.Dialects.SqLite;

[CollectionDefinition("SQLite E2E", DisableParallelization = true)]
public sealed class SqLiteCollection : ICollectionFixture<SqLiteFixture>;
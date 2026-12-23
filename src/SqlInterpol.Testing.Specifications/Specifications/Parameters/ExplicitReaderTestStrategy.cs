using System.Data.Common;
using SqlInterpol.AdoNet;

namespace SqlInterpol.Testing.Specifications;

/// <summary>
/// Test-only <see cref="IParameterBinderStrategy"/> passed explicitly to <c>ExecuteReader</c> / <c>ExecuteReaderAsync</c>
/// (never globally registered) to verify <c>OutputAwareDbDataReader</c> forwards explicit strategies on close/dispose.
/// </summary>
public sealed class ExplicitReaderTestStrategy(int outputValue) : IParameterBinderStrategy
{
    public sealed record ProviderBox(int Value);

    public int PopulateCallCount { get; private set; }
    public int NormalizeCallCount { get; private set; }

    public string GetParameterName(string name) => name;

    public void ConfigureCommand(DbCommand command) { }

    public bool ShouldSuppressDbType(Type clrType) => false;

    public void PopulateOutputParameters(
        DbCommand command,
        SqlQueryParameterCollection parameters,
        int bindStartIndex)
    {
        PopulateCallCount++;
        command.Parameters[bindStartIndex].Value = new ProviderBox(outputValue);
    }

    public object? NormalizeOutputValue(object? rawValue)
    {
        NormalizeCallCount++;
        return rawValue is ProviderBox box ? box.Value : rawValue;
    }
}

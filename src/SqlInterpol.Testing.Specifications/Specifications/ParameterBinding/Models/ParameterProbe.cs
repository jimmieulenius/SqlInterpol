using SqlInterpol.Schema;

namespace SqlInterpol.Testing.Specifications;

[SqlTable("ParamProbes")]
public class ParameterProbe
{
    public int Id { get; set; }
    public long? NullableCount { get; set; }
    public string? Label { get; set; }
    public byte[]? Payload { get; set; }
    public decimal? Amount { get; set; }
    public long? FlagsInt { get; set; }
    public string? FlagsText { get; set; }
}

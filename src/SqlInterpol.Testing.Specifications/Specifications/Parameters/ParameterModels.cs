using SqlInterpol.Schema;

namespace SqlInterpol.Testing.Specifications;

[SqlTable(name: "Products", schema: "dbo")]
public sealed class ParameterProduct
{
    public int Id { get; set; }

    [SqlColumn("PROD_NAME")]
    public string Name { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public decimal Price { get; set; }

    public static readonly byte[] SampleBinaryPayload = [0xAA, 0xBB];
}

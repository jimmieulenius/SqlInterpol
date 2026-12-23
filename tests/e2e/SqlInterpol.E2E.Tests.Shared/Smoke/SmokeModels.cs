using SqlInterpol.Schema;

namespace SqlInterpol.E2E.Tests.Shared.Smoke;

[SqlTable("SmokeItems")]
public sealed class SmokeItem
{
    [SqlColumn("Id")]
    public int Id { get; set; }

    [SqlColumn("Label")]
    public string Label { get; set; } = string.Empty;

    [SqlColumn("Amount")]
    public decimal Amount { get; set; }

    [SqlColumn("Note")]
    public string? Note { get; set; }
}

public sealed class SmokeItemSummary
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
}

[SqlTable("SmokePayloads")]
public sealed class SmokePayload
{
    [SqlColumn("Id")]
    public int Id { get; set; }

    [SqlColumn("Payload")]
    public byte[] Payload { get; set; } = [];

    [SqlColumn("CorrelationId")]
    public Guid CorrelationId { get; set; }

    [SqlColumn("CreatedUtc")]
    public DateTime CreatedUtc { get; set; }

    [SqlColumn("EventDate")]
    public DateOnly EventDate { get; set; }

    [SqlColumn("EventTime")]
    public TimeOnly EventTime { get; set; }

    [SqlColumn("RecordedAt")]
    public DateTimeOffset RecordedAt { get; set; }
}

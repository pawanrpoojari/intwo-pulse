namespace IntwoPulse.Domain.Entities;

public sealed class AuditEvent
{
    public long AuditEventId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? UserId { get; set; }

    public required string Action { get; set; }

    public string? TargetType { get; set; }

    public string? TargetId { get; set; }

    public string? Detail { get; set; }

    public DateTime CreatedUtc { get; set; }
}

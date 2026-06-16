namespace IntwoPulse.Domain.Entities;

public sealed class CustomerDynamicsConfig
{
    public Guid ConfigId { get; set; }

    public Guid CustomerId { get; set; }

    public required string EntraTenantId { get; set; }

    public required string EnvironmentUrl { get; set; }

    public string? DefaultLegalEntity { get; set; }

    public bool AdminConsentGranted { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedUtc { get; set; }

    public Customer Customer { get; set; } = null!;
}

namespace IntwoPulse.Domain.Entities;

public sealed class FeatureFlag
{
    public Guid FeatureFlagId { get; set; }

    public Guid UserId { get; set; }

    public required string FeatureKey { get; set; }

    public bool IsEnabled { get; set; } = true;

    public User User { get; set; } = null!;
}

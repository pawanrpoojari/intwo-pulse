using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Domain.Entities;

public sealed class User
{
    public Guid UserId { get; set; }

    public required string EntraObjectId { get; set; }

    public required string EntraTenantId { get; set; }

    public required string Email { get; set; }

    public string? DisplayName { get; set; }

    public UserStatus Status { get; set; } = UserStatus.Pending;

    public bool IsIntwoAdmin { get; set; }

    public Guid? CustomerId { get; set; }

    public DateTime CreatedUtc { get; set; }

    public DateTime? ApprovedUtc { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public Customer? Customer { get; set; }

    public ICollection<UserLegalEntity> LegalEntities { get; set; } = [];

    public ICollection<FeatureFlag> FeatureFlags { get; set; } = [];
}

namespace IntwoPulse.Domain.Entities;

public sealed class UserLegalEntity
{
    public Guid UserLegalEntityId { get; set; }

    public Guid UserId { get; set; }

    public required string LegalEntity { get; set; }

    public User User { get; set; } = null!;
}

using IntwoPulse.Application.Abstractions;

namespace IntwoPulse.Infrastructure.Persistence;

public sealed class TenantContext : ITenantContext
{
    public Guid? CustomerId { get; private set; }

    public Guid? UserId { get; private set; }

    public string? EntraTenantId { get; private set; }

    public string? EntraObjectId { get; private set; }

    public bool IsIntwoAdmin { get; private set; }

    public void SetContext(
        Guid? customerId,
        Guid? userId,
        string entraTenantId,
        string entraObjectId,
        bool isIntwoAdmin)
    {
        CustomerId = customerId;
        UserId = userId;
        EntraTenantId = entraTenantId;
        EntraObjectId = entraObjectId;
        IsIntwoAdmin = isIntwoAdmin;
    }
}

using IntwoPulse.Application.Abstractions;

namespace IntwoPulse.Infrastructure.Persistence;

public sealed class TenantContext : ITenantContext
{
    public Guid? CustomerId { get; private set; }

    public string? EntraTenantId { get; private set; }

    public string? EntraObjectId { get; private set; }

    public bool IsIntwoAdmin { get; private set; }

    public void SetContext(Guid? customerId, string entraTenantId, string entraObjectId, bool isIntwoAdmin)
    {
        CustomerId = customerId;
        EntraTenantId = entraTenantId;
        EntraObjectId = entraObjectId;
        IsIntwoAdmin = isIntwoAdmin;
    }
}

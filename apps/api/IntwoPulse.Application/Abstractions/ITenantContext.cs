namespace IntwoPulse.Application.Abstractions;

/// <summary>
/// Tenant isolation context populated only from validated auth claims — never from request input.
/// </summary>
public interface ITenantContext
{
    Guid? CustomerId { get; }

    string? EntraTenantId { get; }

    string? EntraObjectId { get; }

    bool IsIntwoAdmin { get; }

    void SetContext(Guid? customerId, string entraTenantId, string entraObjectId, bool isIntwoAdmin);
}

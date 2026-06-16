namespace IntwoPulse.Application.Dtos;

public sealed record AssignCustomerRequest(Guid CustomerId);

public sealed record SetLegalEntitiesRequest(IReadOnlyList<string> LegalEntities);

public sealed record SetFeatureFlagsRequest(IReadOnlyList<FeatureFlagInput> Features);

public sealed record FeatureFlagInput(string FeatureKey, bool IsEnabled);

public sealed record CreateCustomerRequest(string Name, bool IsActive = true);

public sealed record UpdateCustomerRequest(string Name, bool IsActive);

public sealed record CreateDynamicsConfigRequest(
    string EntraTenantId,
    string EnvironmentUrl,
    string? DefaultLegalEntity,
    bool IsActive = true);

public sealed record UpdateDynamicsConfigRequest(
    Guid ConfigId,
    string EntraTenantId,
    string EnvironmentUrl,
    string? DefaultLegalEntity,
    bool AdminConsentGranted,
    bool IsActive);

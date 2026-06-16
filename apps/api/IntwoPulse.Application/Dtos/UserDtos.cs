using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Application.Dtos;

public sealed record UserProfileDto(
    Guid UserId,
    string Email,
    string? DisplayName,
    UserStatus Status,
    bool IsIntwoAdmin,
    Guid? CustomerId,
    string? CustomerName,
    IReadOnlyList<string> LegalEntities,
    IReadOnlyList<FeatureFlagDto> Features);

public sealed record FeatureFlagDto(string FeatureKey, bool IsEnabled);

public sealed record UserSummaryDto(
    Guid UserId,
    string Email,
    string? DisplayName,
    UserStatus Status,
    bool IsIntwoAdmin,
    Guid? CustomerId,
    string? CustomerName,
    DateTime CreatedUtc,
    DateTime? ApprovedUtc);

public sealed record CustomerDto(
    Guid CustomerId,
    string Name,
    bool IsActive,
    DateTime CreatedUtc,
    DateTime ModifiedUtc);

public sealed record CustomerDynamicsConfigDto(
    Guid ConfigId,
    Guid CustomerId,
    string EntraTenantId,
    string EnvironmentUrl,
    string? DefaultLegalEntity,
    bool AdminConsentGranted,
    bool IsActive,
    DateTime CreatedUtc);

public sealed record AdminConsentUrlDto(string Url, string EntraTenantId, string Instructions);

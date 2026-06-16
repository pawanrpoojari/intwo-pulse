using IntwoPulse.Domain.Entities;
using IntwoPulse.Domain.Enums;
using IntwoPulse.Application.Dtos;

namespace IntwoPulse.Application.Mapping;

public static class UserMapping
{
    public static UserProfileDto ToProfileDto(User user) =>
        new(
            user.UserId,
            user.Email,
            user.DisplayName,
            user.Status,
            user.IsIntwoAdmin,
            user.CustomerId,
            user.Customer?.Name,
            user.LegalEntities.Select(le => le.LegalEntity).ToList(),
            user.FeatureFlags.Select(f => new FeatureFlagDto(f.FeatureKey, f.IsEnabled)).ToList());

    public static UserSummaryDto ToSummaryDto(User user) =>
        new(
            user.UserId,
            user.Email,
            user.DisplayName,
            user.Status,
            user.IsIntwoAdmin,
            user.CustomerId,
            user.Customer?.Name,
            user.CreatedUtc,
            user.ApprovedUtc);

    public static CustomerDto ToDto(Customer customer) =>
        new(customer.CustomerId, customer.Name, customer.IsActive, customer.CreatedUtc, customer.ModifiedUtc);

    public static CustomerDynamicsConfigDto ToDto(CustomerDynamicsConfig config) =>
        new(
            config.ConfigId,
            config.CustomerId,
            config.EntraTenantId,
            config.EnvironmentUrl,
            config.DefaultLegalEntity,
            config.AdminConsentGranted,
            config.IsActive,
            config.CreatedUtc);
}

using FluentValidation;
using IntwoPulse.Api.Extensions;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Dtos;
using IntwoPulse.Application.Mapping;
using IntwoPulse.Domain.Entities;
using IntwoPulse.Domain.Enums;
using IntwoPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace IntwoPulse.Api.Endpoints;

public static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin")
            .RequireAuthorization("IntwoAdmin");

        admin.MapGet("/users", ListUsersAsync).WithName("ListUsers");
        admin.MapGet("/users/{id:guid}", GetUserAsync).WithName("GetUser");
        admin.MapPost("/users/{id:guid}/approve", ApproveUserAsync).WithName("ApproveUser");
        admin.MapPost("/users/{id:guid}/disable", DisableUserAsync).WithName("DisableUser");
        admin.MapPost("/users/{id:guid}/assign-customer", AssignCustomerAsync).WithName("AssignCustomer");
        admin.MapPut("/users/{id:guid}/legal-entities", SetLegalEntitiesAsync).WithName("SetLegalEntities");
        admin.MapPut("/users/{id:guid}/features", SetFeaturesAsync).WithName("SetFeatures");

        admin.MapGet("/customers", ListCustomersAsync).WithName("ListCustomers");
        admin.MapPost("/customers", CreateCustomerAsync).WithName("CreateCustomer");
        admin.MapPut("/customers/{id:guid}", UpdateCustomerAsync).WithName("UpdateCustomer");

        admin.MapGet("/customers/{id:guid}/dynamics-config", GetDynamicsConfigsAsync).WithName("GetDynamicsConfigs");
        admin.MapPost("/customers/{id:guid}/dynamics-config", CreateDynamicsConfigAsync).WithName("CreateDynamicsConfig");
        admin.MapPut("/customers/{id:guid}/dynamics-config", UpdateDynamicsConfigAsync).WithName("UpdateDynamicsConfig");
        admin.MapGet("/customers/{id:guid}/admin-consent-url", GetAdminConsentUrlAsync).WithName("GetAdminConsentUrl");

        return api;
    }

    private static async Task<IResult> ListUsersAsync(
        [FromQuery] UserStatus? status,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var query = db.Users
            .AsNoTracking()
            .Include(u => u.Customer)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(u => u.Status == status.Value);
        }

        var users = await query
            .OrderByDescending(u => u.CreatedUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(users.Select(UserMapping.ToSummaryDto));
    }

    private static async Task<IResult> GetUserAsync(
        Guid id,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(u => u.Customer)
            .Include(u => u.LegalEntities)
            .Include(u => u.FeatureFlags)
            .FirstOrDefaultAsync(u => u.UserId == id, cancellationToken);

        if (user is null)
        {
            return NotFoundUser(id);
        }

        return Results.Ok(UserMapping.ToProfileDto(user));
    }

    private static async Task<IResult> ApproveUserAsync(
        Guid id,
        AppDbContext db,
        IAuditWriter audit,
        ITenantContext tenant,
        CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(db, id, cancellationToken);
        if (user is null)
        {
            return NotFoundUser(id);
        }

        user.Status = UserStatus.Approved;
        user.ApprovedUtc = DateTime.UtcNow;
        user.ApprovedByUserId = tenant.UserId;
        await db.SaveChangesAsync(cancellationToken);

        await audit.WriteAsync(
            user.CustomerId,
            tenant.UserId,
            "user.approve",
            "User",
            user.UserId.ToString(),
            null,
            cancellationToken);

        return Results.Ok(UserMapping.ToSummaryDto(user));
    }

    private static async Task<IResult> DisableUserAsync(
        Guid id,
        AppDbContext db,
        IAuditWriter audit,
        ITenantContext tenant,
        CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(db, id, cancellationToken);
        if (user is null)
        {
            return NotFoundUser(id);
        }

        user.Status = UserStatus.Disabled;
        await db.SaveChangesAsync(cancellationToken);

        await audit.WriteAsync(
            user.CustomerId,
            tenant.UserId,
            "user.disable",
            "User",
            user.UserId.ToString(),
            null,
            cancellationToken);

        return Results.Ok(UserMapping.ToSummaryDto(user));
    }

    private static async Task<IResult> AssignCustomerAsync(
        Guid id,
        AssignCustomerRequest request,
        IValidator<AssignCustomerRequest> validator,
        AppDbContext db,
        IAuditWriter audit,
        ITenantContext tenant,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var user = await FindUserAsync(db, id, cancellationToken);
        if (user is null)
        {
            return NotFoundUser(id);
        }

        var customerExists = await db.Customers.AnyAsync(c => c.CustomerId == request.CustomerId, cancellationToken);
        if (!customerExists)
        {
            return Results.Problem(
                detail: "The specified customer does not exist.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Customer not found");
        }

        user.CustomerId = request.CustomerId;
        await db.SaveChangesAsync(cancellationToken);

        await audit.WriteAsync(
            request.CustomerId,
            tenant.UserId,
            "user.assign-customer",
            "User",
            user.UserId.ToString(),
            $"Assigned to customer {request.CustomerId}",
            cancellationToken);

        return Results.Ok(UserMapping.ToSummaryDto(user));
    }

    private static async Task<IResult> SetLegalEntitiesAsync(
        Guid id,
        SetLegalEntitiesRequest request,
        IValidator<SetLegalEntitiesRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var user = await db.Users
            .IgnoreQueryFilters()
            .Include(u => u.LegalEntities)
            .FirstOrDefaultAsync(u => u.UserId == id, cancellationToken);

        if (user is null)
        {
            return NotFoundUser(id);
        }

        db.UserLegalEntities.RemoveRange(user.LegalEntities);
        foreach (var legalEntity in request.LegalEntities.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            db.UserLegalEntities.Add(new UserLegalEntity
            {
                UserId = user.UserId,
                LegalEntity = legalEntity,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(request.LegalEntities);
    }

    private static async Task<IResult> SetFeaturesAsync(
        Guid id,
        SetFeatureFlagsRequest request,
        IValidator<SetFeatureFlagsRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var user = await db.Users
            .IgnoreQueryFilters()
            .Include(u => u.FeatureFlags)
            .FirstOrDefaultAsync(u => u.UserId == id, cancellationToken);

        if (user is null)
        {
            return NotFoundUser(id);
        }

        foreach (var feature in request.Features)
        {
            var existing = user.FeatureFlags.FirstOrDefault(f =>
                f.FeatureKey.Equals(feature.FeatureKey, StringComparison.OrdinalIgnoreCase));

            if (existing is null)
            {
                db.FeatureFlags.Add(new FeatureFlag
                {
                    UserId = user.UserId,
                    FeatureKey = feature.FeatureKey,
                    IsEnabled = feature.IsEnabled,
                });
            }
            else
            {
                existing.IsEnabled = feature.IsEnabled;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(request.Features.Select(f => new FeatureFlagDto(f.FeatureKey, f.IsEnabled)));
    }

    private static async Task<IResult> ListCustomersAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var customers = await db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return Results.Ok(customers.Select(UserMapping.ToDto));
    }

    private static async Task<IResult> CreateCustomerAsync(
        CreateCustomerRequest request,
        IValidator<CreateCustomerRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var customer = new Customer
        {
            Name = request.Name,
            IsActive = request.IsActive,
            CreatedUtc = DateTime.UtcNow,
            ModifiedUtc = DateTime.UtcNow,
        };

        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/admin/customers/{customer.CustomerId}", UserMapping.ToDto(customer));
    }

    private static async Task<IResult> UpdateCustomerAsync(
        Guid id,
        UpdateCustomerRequest request,
        IValidator<UpdateCustomerRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == id, cancellationToken);
        if (customer is null)
        {
            return Results.Problem(
                detail: "Customer not found.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found");
        }

        customer.Name = request.Name;
        customer.IsActive = request.IsActive;
        customer.ModifiedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(UserMapping.ToDto(customer));
    }

    private static async Task<IResult> GetDynamicsConfigsAsync(
        Guid id,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await CustomerExistsAsync(db, id, cancellationToken))
        {
            return CustomerNotFound(id);
        }

        var configs = await db.DynamicsConfigs
            .AsNoTracking()
            .Where(c => c.CustomerId == id)
            .ToListAsync(cancellationToken);

        return Results.Ok(configs.Select(UserMapping.ToDto));
    }

    private static async Task<IResult> CreateDynamicsConfigAsync(
        Guid id,
        CreateDynamicsConfigRequest request,
        IValidator<CreateDynamicsConfigRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        if (!await CustomerExistsAsync(db, id, cancellationToken))
        {
            return CustomerNotFound(id);
        }

        var config = new CustomerDynamicsConfig
        {
            CustomerId = id,
            EntraTenantId = request.EntraTenantId,
            EnvironmentUrl = request.EnvironmentUrl.TrimEnd('/'),
            DefaultLegalEntity = request.DefaultLegalEntity,
            IsActive = request.IsActive,
            CreatedUtc = DateTime.UtcNow,
        };

        db.DynamicsConfigs.Add(config);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/v1/admin/customers/{id}/dynamics-config",
            UserMapping.ToDto(config));
    }

    private static async Task<IResult> UpdateDynamicsConfigAsync(
        Guid id,
        UpdateDynamicsConfigRequest request,
        IValidator<UpdateDynamicsConfigRequest> validator,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (validation.ToValidationProblem() is { } problem)
        {
            return problem;
        }

        var config = await db.DynamicsConfigs
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.CustomerId == id && c.ConfigId == request.ConfigId, cancellationToken);

        if (config is null)
        {
            return Results.Problem(
                detail: "Dynamics configuration not found for this customer.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Not found");
        }

        config.EntraTenantId = request.EntraTenantId;
        config.EnvironmentUrl = request.EnvironmentUrl.TrimEnd('/');
        config.DefaultLegalEntity = request.DefaultLegalEntity;
        config.AdminConsentGranted = request.AdminConsentGranted;
        config.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(UserMapping.ToDto(config));
    }

    private static Task<IResult> GetAdminConsentUrlAsync(
        Guid id,
        AppDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken) =>
        GetAdminConsentUrlCoreAsync(id, db, configuration, cancellationToken);

    private static async Task<IResult> GetAdminConsentUrlCoreAsync(
        Guid id,
        AppDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var config = await db.DynamicsConfigs
            .AsNoTracking()
            .Where(c => c.CustomerId == id && c.IsActive)
            .OrderByDescending(c => c.CreatedUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (config is null)
        {
            return Results.Problem(
                detail: "Add a Dynamics configuration for this customer before generating an admin-consent URL.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Configuration not found");
        }

        var apiClientId = configuration["AzureAd:ClientId"]
            ?? configuration["EntraClients:ApiClientId"];
        var redirectUri = configuration["IntwoPortal:AdminConsentRedirectUri"];

        if (string.IsNullOrWhiteSpace(apiClientId) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return Results.Problem(
                detail: "AzureAd:ClientId and IntwoPortal:AdminConsentRedirectUri must be configured.",
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Configuration error");
        }

        var url =
            $"https://login.microsoftonline.com/{config.EntraTenantId}/adminconsent" +
            $"?client_id={Uri.EscapeDataString(apiClientId)}" +
            $"&redirect_uri={Uri.EscapeDataString(redirectUri)}";

        var dto = new AdminConsentUrlDto(
            url,
            config.EntraTenantId,
            "Send this link to the customer's Global Admin. After they consent, set AdminConsentGranted to true on the Dynamics config.");

        return Results.Ok(dto);
    }

    private static async Task<User?> FindUserAsync(AppDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Users
            .IgnoreQueryFilters()
            .Include(u => u.Customer)
            .FirstOrDefaultAsync(u => u.UserId == id, cancellationToken);

    private static async Task<bool> CustomerExistsAsync(AppDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Customers.AnyAsync(c => c.CustomerId == id, cancellationToken);

    private static IResult NotFoundUser(Guid id) =>
        Results.Problem(
            detail: $"User '{id}' was not found.",
            statusCode: StatusCodes.Status404NotFound,
            title: "User not found");

    private static IResult CustomerNotFound(Guid id) =>
        Results.Problem(
            detail: $"Customer '{id}' was not found.",
            statusCode: StatusCodes.Status404NotFound,
            title: "Customer not found");
}

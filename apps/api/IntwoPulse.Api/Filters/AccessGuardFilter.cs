using IntwoPulse.Api.Filters;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Domain.Enums;
using IntwoPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IntwoPulse.Api.Filters;

public sealed class AccessGuardFilter(AppDbContext db, ID365Client d365, ITenantContext tenant)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var user = await db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.EntraObjectId == tenant.EntraObjectId && u.EntraTenantId == tenant.EntraTenantId,
                context.HttpContext.RequestAborted);

        if (user is null || user.Status != UserStatus.Approved)
        {
            return AccessDenied("Your account is awaiting Intwo approval.");
        }

        if (user.CustomerId is null)
        {
            return AccessDenied("Your account is not yet assigned to an organization.");
        }

        var feature = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<RequiredFeatureAttribute>();
        if (feature is not null &&
            !await db.FeatureFlags.AnyAsync(
                f => f.UserId == user.UserId && f.FeatureKey == feature.Key && f.IsEnabled,
                context.HttpContext.RequestAborted))
        {
            return AccessDenied("This feature is not enabled for your account.");
        }

        if (!await d365.IsUserActiveAsync(user, context.HttpContext.RequestAborted))
        {
            return AccessDenied("You are not an active user in your organization's Dynamics 365 environment.");
        }

        return await next(context);
    }

    private static IResult AccessDenied(string message) =>
        Results.Problem(detail: message, statusCode: StatusCodes.Status403Forbidden, title: "Access denied");
}

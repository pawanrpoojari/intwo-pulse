using IntwoPulse.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;

namespace IntwoPulse.Api.Authorization;

public sealed class IntwoAdminRequirement : IAuthorizationRequirement;

public sealed class IntwoAdminAuthorizationHandler(ITenantContext tenant)
    : AuthorizationHandler<IntwoAdminRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        IntwoAdminRequirement requirement)
    {
        if (tenant.IsIntwoAdmin)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

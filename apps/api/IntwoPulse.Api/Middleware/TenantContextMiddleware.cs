namespace IntwoPulse.Api.Middleware;

/// <summary>
/// Placeholder until authentication is implemented in Phase 3.
/// Will populate ITenantContext from validated token claims only — never from request input.
/// </summary>
public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // TODO Phase 3: resolve oid/tid from ClaimsPrincipal and set ITenantContext.
        await next(context);
    }
}

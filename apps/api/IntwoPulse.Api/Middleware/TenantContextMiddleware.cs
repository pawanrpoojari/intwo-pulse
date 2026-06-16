using IntwoPulse.Application.Abstractions;
using IntwoPulse.Infrastructure.Persistence;
using IntwoPulse.Api.Extensions;
using Microsoft.EntityFrameworkCore;

namespace IntwoPulse.Api.Middleware;

public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContext tenant, AppDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var oid = context.User.GetEntraObjectId();
            var tid = context.User.GetEntraTenantId();

            if (!string.IsNullOrWhiteSpace(oid) && !string.IsNullOrWhiteSpace(tid))
            {
                var user = await db.Users
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        u => u.EntraObjectId == oid && u.EntraTenantId == tid,
                        context.RequestAborted);

                var isAdmin = user?.IsIntwoAdmin == true;
                tenant.SetContext(user?.CustomerId, user?.UserId, tid, oid, isAdmin);
            }
        }

        await next(context);
    }
}

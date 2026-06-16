using System.Security.Claims;
using Microsoft.Identity.Web;

namespace IntwoPulse.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string? GetEntraObjectId(this ClaimsPrincipal user)
    {
        var oid = user.GetObjectId();
        if (!string.IsNullOrWhiteSpace(oid))
        {
            return oid;
        }

        return user.FindFirstValue("oid")
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
    }

    public static string? GetEntraTenantId(this ClaimsPrincipal user)
    {
        var tid = user.GetTenantId();
        if (!string.IsNullOrWhiteSpace(tid))
        {
            return tid;
        }

        return user.FindFirstValue("tid")
            ?? user.FindFirstValue("http://schemas.microsoft.com/identity/claims/tenantid");
    }

    /// <summary>
    /// Access tokens for a custom API often omit email unless openid/profile scopes
    /// or optional claims are configured — try every common Microsoft claim type.
    /// </summary>
    public static string? GetEmail(this ClaimsPrincipal user) =>
        user.FindFirstValue("preferred_username")
        ?? user.FindFirstValue("upn")
        ?? user.FindFirstValue(ClaimTypes.Upn)
        ?? user.FindFirstValue("unique_name")
        ?? user.FindFirstValue("email")
        ?? user.FindFirstValue(ClaimTypes.Email)
        ?? user.FindFirstValue("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn");

    public static string? GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue("name")
        ?? user.FindFirstValue(ClaimTypes.Name);
}

using IntwoPulse.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace IntwoPulse.Infrastructure.Security;

public sealed class UserAssertionProvider(IHttpContextAccessor httpContextAccessor) : IUserAssertionProvider
{
    public string? GetUserAssertion()
    {
        var header = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        const string prefix = "Bearer ";
        return header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? header[prefix.Length..].Trim()
            : header.Trim();
    }
}

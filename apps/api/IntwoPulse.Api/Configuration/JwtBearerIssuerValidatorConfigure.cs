using IntwoPulse.Application.Abstractions;
using IntwoPulse.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IntwoPulse.Api.Configuration;

public sealed class JwtBearerIssuerValidatorConfigure(IOnboardedTenantRegistry registry)
    : IPostConfigureOptions<JwtBearerOptions>
{
    public void PostConfigure(string? name, JwtBearerOptions options)
    {
        if (!string.Equals(name, JwtBearerDefaults.AuthenticationScheme, StringComparison.Ordinal))
        {
            return;
        }

        options.TokenValidationParameters.IssuerValidator = (issuer, _, _) =>
        {
            if (!registry.IsIssuerAllowed(issuer))
            {
                throw new SecurityTokenInvalidIssuerException(
                    "This Microsoft tenant has not been onboarded to Intwo Pulse.");
            }

            return issuer;
        };
    }
}

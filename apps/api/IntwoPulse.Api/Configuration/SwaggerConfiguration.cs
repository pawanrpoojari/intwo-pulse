using Microsoft.OpenApi.Models;

namespace IntwoPulse.Api.Configuration;

public static class SwaggerConfiguration
{
    public static IServiceCollection AddIntwoSwagger(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var apiClientId = configuration["AzureAd:ClientId"]
            ?? configuration["EntraClients:ApiClientId"]
            ?? throw new InvalidOperationException("AzureAd:ClientId is not configured.");
        var portalClientId = configuration["EntraClients:PortalClientId"]
            ?? throw new InvalidOperationException("EntraClients:PortalClientId is not configured.");
        var scope = $"api://{apiClientId}/access_as_user";

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Intwo Pulse API",
                Version = "v1",
                Description =
                    "Multi-tenant API for Intwo Pulse. Click Authorize, leave Client secret blank, sign in with Microsoft.",
            });

            options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri(
                            "https://login.microsoftonline.com/organizations/oauth2/v2.0/authorize"),
                        TokenUrl = new Uri(
                            "https://login.microsoftonline.com/organizations/oauth2/v2.0/token"),
                        Scopes = new Dictionary<string, string>
                        {
                            [scope] = "Access Intwo Pulse API as the signed-in user",
                            ["openid"] = "Sign in (required for user identity claims)",
                            ["profile"] = "Read your profile",
                            ["email"] = "Read your email address",
                        },
                    },
                },
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "oauth2",
                        },
                    },
                    [scope, "openid", "profile", "email"]
                },
            });
        });

        services.AddSingleton(new SwaggerUiOptions(portalClientId, scope));
        return services;
    }

    public static WebApplication UseIntwoSwagger(this WebApplication app, IConfiguration configuration)
    {
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        var portalClientId = configuration["EntraClients:PortalClientId"]!;
        var apiClientId = configuration["AzureAd:ClientId"]!;
        var scope = $"api://{apiClientId}/access_as_user";
        var redirectUri = configuration["Swagger:OAuthRedirectUri"]
            ?? "http://localhost:5140/swagger/oauth2-redirect.html";

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Intwo Pulse API v1");
            options.OAuthClientId(portalClientId);
            options.OAuthUsePkce();
            options.OAuthScopes(scope, "openid", "profile", "email");
            options.OAuth2RedirectUrl(redirectUri);
            options.OAuthConfigObject.UseBasicAuthenticationWithAccessCodeGrant = false;
            options.ConfigObject.AdditionalItems["persistAuthorization"] = true;
        });

        return app;
    }

    public sealed record SwaggerUiOptions(string PortalClientId, string Scope);
}

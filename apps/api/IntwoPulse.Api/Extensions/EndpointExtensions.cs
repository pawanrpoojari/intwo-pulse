using IntwoPulse.Api.Filters;
using Microsoft.AspNetCore.Builder;

namespace IntwoPulse.Api.Extensions;

public static class EndpointExtensions
{
    public static RouteHandlerBuilder RequireFeature(this RouteHandlerBuilder builder, string featureKey) =>
        builder
            .WithMetadata(new RequiredFeatureAttribute(featureKey))
            .AddEndpointFilter<AccessGuardFilter>();
}

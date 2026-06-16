using IntwoPulse.Api.Extensions;
using IntwoPulse.Application.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace IntwoPulse.Api.Endpoints;

public static class MetadataEndpoints
{
    public static RouteGroupBuilder MapMetadataEndpoints(this RouteGroupBuilder api)
    {
        var meta = api.MapGroup("/purchase-requisitions/metadata").RequireAuthorization();

        meta.MapGet("/categories", async (ID365MetadataCache cache, CancellationToken ct) =>
                Results.Ok(await cache.GetCategoriesAsync(ct)))
            .RequireFeature("purchase-requisitions")
            .WithName("ListProcurementCategories");

        meta.MapGet("/units", async (ID365MetadataCache cache, CancellationToken ct) =>
                Results.Ok(await cache.GetUnitsAsync(ct)))
            .RequireFeature("purchase-requisitions")
            .WithName("ListUnitsOfMeasure");

        meta.MapGet("/currencies", async (ID365MetadataCache cache, CancellationToken ct) =>
                Results.Ok(await cache.GetCurrenciesAsync(ct)))
            .RequireFeature("purchase-requisitions")
            .WithName("ListCurrencies");

        meta.MapGet("/vendors", async (ID365MetadataCache cache, CancellationToken ct) =>
                Results.Ok(await cache.GetVendorsAsync(ct)))
            .RequireFeature("purchase-requisitions")
            .WithName("ListVendors");

        return api;
    }
}

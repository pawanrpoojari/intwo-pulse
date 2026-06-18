using System.Text.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Dtos;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace IntwoPulse.Infrastructure.Dynamics;

public sealed class D365MetadataCacheService(
    HttpClient http,
    IOboTokenService obo,
    ITenantResolver tenants,
    ITenantContext tenant,
    IUserAssertionProvider userAssertion,
    IMemoryCache cache,
    IOptions<DynamicsOptions> options) : ID365MetadataCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IReadOnlyList<ProcurementCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        GetOrLoadAsync(
            "categories",
            async (config, token) =>
            {
                var url =
                    $"{config.EnvironmentUrl}/data/ProductCategories?$select=ProductCategoryHierarchyName,CategoryName,FriendlyCategoryName&$top=500";
                var rows = await FetchRowsAsync<ProcurementCategoryOData>(url, token, cancellationToken);
                IReadOnlyList<ProcurementCategoryDto> items = rows
                    .Where(IsProcurementCategory)
                    .Select(x => new ProcurementCategoryDto(
                        x.CategoryName ?? string.Empty,
                        x.FriendlyCategoryName ?? x.CategoryName ?? string.Empty))
                    .ToList();
                return items;
            },
            cancellationToken);

    public Task<IReadOnlyList<UnitOfMeasureDto>> GetUnitsAsync(CancellationToken cancellationToken) =>
        GetOrLoadAsync(
            "units",
            async (config, token) =>
            {
                var url = $"{config.EnvironmentUrl}/data/UnitsOfMeasure?$select=UnitSymbol,UnitDescription&$top=500";
                return await FetchListAsync<UnitOfMeasureOData, UnitOfMeasureDto>(
                    url,
                    token,
                    x => new UnitOfMeasureDto(
                        x.UnitSymbol ?? string.Empty,
                        x.UnitDescription ?? x.UnitSymbol ?? string.Empty),
                    cancellationToken);
            },
            cancellationToken);

    public Task<IReadOnlyList<CurrencyDto>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
        GetOrLoadAsync(
            "currencies",
            async (config, token) =>
            {
                var url = $"{config.EnvironmentUrl}/data/Currencies?$select=CurrencyCode,Name&$top=500";
                return await FetchListAsync<CurrencyOData, CurrencyDto>(
                    url,
                    token,
                    x => new CurrencyDto(x.CurrencyCode ?? string.Empty, x.Name ?? x.CurrencyCode ?? string.Empty),
                    cancellationToken);
            },
            cancellationToken);

    public Task<IReadOnlyList<VendorDto>> GetVendorsAsync(CancellationToken cancellationToken) =>
        GetOrLoadAsync(
            "vendors",
            async (config, token) =>
            {
                var url = $"{config.EnvironmentUrl}/data/VendorsV2?$select=VendorAccountNumber,VendorOrganizationName&$top=500";
                return await FetchListAsync<VendorOData, VendorDto>(
                    url,
                    token,
                    x => new VendorDto(
                        x.VendorAccountNumber ?? string.Empty,
                        x.VendorOrganizationName ?? x.VendorAccountNumber ?? string.Empty),
                    cancellationToken);
            },
            cancellationToken);

    private async Task<IReadOnlyList<TDto>> GetOrLoadAsync<TDto>(
        string entityKey,
        Func<DynamicsTenantConfig, string, Task<IReadOnlyList<TDto>>> loader,
        CancellationToken cancellationToken)
    {
        if (tenant.CustomerId is null)
        {
            throw new InvalidOperationException("The current user is not assigned to a customer.");
        }

        var cacheKey = $"{tenant.CustomerId.Value}:{entityKey}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<TDto>? cached) && cached is not null)
        {
            return cached;
        }

        var config = await tenants.GetDynamicsConfigAsync(tenant.CustomerId.Value, cancellationToken);
        var d365Token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var items = await loader(config, d365Token);

        cache.Set(cacheKey, items, TimeSpan.FromMinutes(options.Value.MetadataCacheMinutes));
        return items;
    }

    private async Task<IReadOnlyList<TRow>> FetchRowsAsync<TRow>(
        string url,
        string token,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var doc = await response.Content.ReadFromJsonAsync<ODataList<TRow>>(JsonOptions, cancellationToken);
        return doc?.Value ?? [];
    }

    private async Task<IReadOnlyList<TDto>> FetchListAsync<TRow, TDto>(
        string url,
        string token,
        Func<TRow, TDto> map,
        CancellationToken cancellationToken)
    {
        var rows = await FetchRowsAsync<TRow>(url, token, cancellationToken);
        return rows.Select(map).ToList();
    }

    private static bool IsProcurementCategory(ProcurementCategoryOData row) =>
        row.ProductCategoryHierarchyName?.Contains("Procurement", StringComparison.OrdinalIgnoreCase) == true;

    private static async Task EnsureD365SuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            $"D365 OData request failed ({(int)response.StatusCode}): {body}",
            null,
            response.StatusCode);
    }

    private async Task<string> AcquireTokenAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var assertion = userAssertion.GetUserAssertion()
            ?? throw new InvalidOperationException("No bearer token is available for On-Behalf-Of exchange.");

        var userOid = tenant.EntraObjectId
            ?? throw new InvalidOperationException("The current token is missing the oid claim.");

        return await obo.AcquireForD365Async(assertion, customerId, userOid, cancellationToken);
    }
}

public sealed class DemoD365MetadataCache : ID365MetadataCache
{
    private static readonly IReadOnlyList<ProcurementCategoryDto> Categories =
    [
        new("COMP", "Computers"),
        new("OFFICE", "Office supplies"),
        new("INFRA", "Infrastructure"),
    ];

    private static readonly IReadOnlyList<UnitOfMeasureDto> Units =
    [
        new("ea", "Each"),
        new("box", "Box"),
        new("kg", "Kilogram"),
    ];

    private static readonly IReadOnlyList<CurrencyDto> Currencies =
    [
        new("USD", "US Dollar"),
        new("EUR", "Euro"),
        new("AED", "UAE Dirham"),
    ];

    private static readonly IReadOnlyList<VendorDto> Vendors =
    [
        new("1001", "Contoso Electronics"),
        new("2002", "Fabrikam Supplies"),
        new("3003", "Adventure Works IT"),
    ];

    public Task<IReadOnlyList<ProcurementCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Categories);

    public Task<IReadOnlyList<UnitOfMeasureDto>> GetUnitsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Units);

    public Task<IReadOnlyList<CurrencyDto>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Currencies);

    public Task<IReadOnlyList<VendorDto>> GetVendorsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Vendors);
}

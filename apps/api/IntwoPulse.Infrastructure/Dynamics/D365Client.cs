using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Dtos;
using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Infrastructure.Dynamics;

public sealed class D365Client(
    HttpClient http,
    IOboTokenService obo,
    ITenantResolver tenants,
    ITenantContext tenant,
    IUserAssertionProvider userAssertion) : ID365Client
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<bool> IsUserActiveAsync(Domain.Entities.User user, CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var escapedEmail = ODataFilter.Escape(user.Email);
        var filter = $"Alias eq '{escapedEmail}' or Email eq '{escapedEmail}'";
        var url = $"{config.EnvironmentUrl}/data/SystemUsers?$filter={Uri.EscapeDataString(filter)}&$select=Alias,Email,Enabled&$top=1";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var doc = await response.Content.ReadFromJsonAsync<ODataList<SystemUserOData>>(JsonOptions, cancellationToken);
        return doc?.Value.Any(u => EmailMatches(u, user.Email) && IsUserEnabled(u)) == true;
    }

    public async Task<IReadOnlyList<PurchaseRequisitionSummaryDto>> ListPurchaseRequisitionsAsync(
        string? status,
        string? search,
        string? legalEntity,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);

        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var escaped = ODataFilter.Escape(search);
            filters.Add($"contains(RequisitionNumber,'{escaped}')");
        }

        var filterClause = filters.Count > 0 ? $"?$filter={Uri.EscapeDataString(string.Join(" and ", filters))}&" : "?";
        var url =
            $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders{filterClause}$orderby=RequisitionNumber desc&$top=500";

        var company = ResolveCompany(legalEntity, config);
        using var request = CreateRequest(HttpMethod.Get, url, token, company);
        using var response = await http.SendAsync(request, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var doc = await response.Content.ReadFromJsonAsync<ODataList<PurchaseRequisitionHeaderOData>>(JsonOptions, cancellationToken);
        var results = doc?.Value.Select(h => MapSummary(h, company)).ToList() ?? [];

        if (!string.IsNullOrWhiteSpace(status)
            && PrWorkflowStatusMapper.TryParseApiStatus(status) is { } filterStatus)
        {
            results = results.Where(r => PrWorkflowStatusMapper.MatchesApiStatusFilter(filterStatus, r.WorkflowStatus)).ToList();
        }

        return results;
    }

    public async Task<PurchaseRequisitionDto?> GetPurchaseRequisitionAsync(string id, CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var lookupCompany = ResolveCompany(null, config);
        var header = await GetHeaderAsync(config, token, id, lookupCompany, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var company = await ResolveCompanyForRequisitionAsync(
            config, token, id, header, legalEntityHint: null, cancellationToken);
        var lines = await ListLinesInternalAsync(config, token, header.RequisitionNumber, company, cancellationToken);
        var requester = await ResolveRequesterDisplayNameAsync(config, token, header, cancellationToken);
        return MapDetail(header, lines, company) with { Requester = requester };
    }

    public async Task<PurchaseRequisitionDto> CreatePurchaseRequisitionAsync(
        CreatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);

        var body = BuildHeaderWriteBody(
            request.DeliveryDate,
            CombineJustificationAndNotes(request.Justification, request.Notes));

        var company = ResolveCompany(request.LegalEntity, config);
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders";
        using var httpRequest = CreateRequest(HttpMethod.Post, url, token, company);
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var created = await response.Content.ReadFromJsonAsync<PurchaseRequisitionHeaderOData>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("D365 returned an empty response when creating a purchase requisition.");

        var detail = MapDetail(created, [], company);
        return detail with
        {
            Currency = request.Currency ?? detail.Currency,
            DeliveryDate = request.DeliveryDate ?? detail.DeliveryDate,
            Justification = CombineJustificationAndNotes(request.Justification, request.Notes) ?? detail.Justification,
        };
    }

    public async Task<PurchaseRequisitionDto> UpdatePurchaseRequisitionAsync(
        string id,
        UpdatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var company = ResolveCompany(request.LegalEntity, config);
        var header = await GetHeaderAsync(config, token, id, company, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase requisition '{id}' was not found.");

        var patch = new Dictionary<string, object?>();
        if (request.DeliveryDate.HasValue)
        {
            patch["DefaultRequestedDate"] = ToODataDateTimeOffset(request.DeliveryDate.Value);
        }

        if (request.Justification is not null)
        {
            patch["RequisitionName"] = request.Justification;
            patch["DefaultBusinessJustificationDetails"] = request.Justification;
        }

        if (patch.Count == 0)
        {
            var currentLines = await ListLinesInternalAsync(config, token, header.RequisitionNumber, company, cancellationToken);
            var current = MapDetail(header, currentLines, company);
            return current with
            {
                Currency = request.Currency ?? current.Currency,
                DeliveryDate = request.DeliveryDate ?? current.DeliveryDate,
                Justification = request.Justification ?? current.Justification,
            };
        }

        var url = BuildHeaderUrl(config, header.RequisitionNumber ?? id);
        using var httpRequest = CreateRequest(HttpMethod.Patch, url, token, company);
        httpRequest.Content = JsonContent.Create(patch, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var lines = await ListLinesInternalAsync(config, token, header.RequisitionNumber, company, cancellationToken);
        var refreshed = await GetHeaderAsync(config, token, id, company, cancellationToken) ?? header;
        var updated = MapDetail(refreshed, lines, company);
        return updated with
        {
            Currency = request.Currency ?? updated.Currency,
            DeliveryDate = request.DeliveryDate ?? updated.DeliveryDate,
            Justification = request.Justification ?? updated.Justification,
        };
    }

    public async Task<IReadOnlyList<PurchaseRequisitionLineDto>> ListLinesAsync(
        string requisitionId,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var company = ResolveCompany(null, config);
        var header = await GetHeaderAsync(config, token, requisitionId, company, cancellationToken);
        return await ListLinesInternalAsync(config, token, header?.RequisitionNumber, company, cancellationToken);
    }

    public async Task<PurchaseRequisitionLineDto> AddLineAsync(
        string requisitionId,
        CreatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var (header, company) = await GetHeaderWithCompanyAsync(
            config, token, requisitionId, request.LegalEntity, cancellationToken);

        var existingLines = await ListLinesInternalAsync(
            config, token, header.RequisitionNumber, company, cancellationToken);
        var nextLineNumber = existingLines.Count == 0
            ? 1
            : existingLines.Max(l => l.LineNumber) + 1;

        var body = BuildLineWriteBody(header.RequisitionNumber!, company, nextLineNumber, request);

        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines";
        using var httpRequest = CreateRequest(HttpMethod.Post, url, token, company);
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var created = await response.Content.ReadFromJsonAsync<PurchaseRequisitionLineOData>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("D365 returned an empty response when adding a line.");

        return MapLine(created);
    }

    public async Task<PurchaseRequisitionLineDto> UpdateLineAsync(
        string requisitionId,
        string lineId,
        UpdatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var (_, company) = await GetHeaderWithCompanyAsync(
            config, token, requisitionId, request.LegalEntity, cancellationToken);

        var patch = new Dictionary<string, object?>();
        if (request.Category is not null)
        {
            patch["ProcurementProductCategoryName"] = request.Category;
        }

        if (request.Description is not null)
        {
            patch["ProductName"] = request.Description;
            patch["LineDescription"] = request.Description;
        }

        if (request.Quantity.HasValue)
        {
            patch["RequestedPurchaseQuantity"] = request.Quantity.Value;
        }

        if (request.Unit is not null)
        {
            patch["PurchaseUnitSymbol"] = request.Unit;
        }

        if (request.UnitPrice.HasValue)
        {
            patch["PurchasePrice"] = request.UnitPrice.Value;
        }

        if (request.Vendor is not null)
        {
            patch["VendorAccountNumber"] = request.Vendor;
        }

        if (request.DeliveryAddress is not null)
        {
            patch["DeliveryAddressName"] = request.DeliveryAddress;
        }

        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines(RecId={lineId})";
        using var httpRequest = CreateRequest(HttpMethod.Patch, url, token, company);
        httpRequest.Content = JsonContent.Create(patch, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var line = await GetLineAsync(config, token, lineId, cancellationToken)
            ?? throw new KeyNotFoundException($"Line '{lineId}' was not found on requisition '{requisitionId}'.");

        return MapLine(line);
    }

    public async Task DeleteLineAsync(string requisitionId, string lineId, CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var (_, company) = await GetHeaderWithCompanyAsync(config, token, requisitionId, null, cancellationToken);
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines(RecId={lineId})";

        using var httpRequest = CreateRequest(HttpMethod.Delete, url, token, company);
        using var response = await http.SendAsync(httpRequest, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);
    }

    public async Task<WorkflowActionResultDto> SubmitToWorkflowAsync(
        string requisitionId,
        string? comment,
        CancellationToken cancellationToken)
    {
        // TODO: Deploy IntwoPulsePRServiceGroup/IntwoPulsePRService to each customer D365 environment
        // before enabling submit in production. Standard OData cannot transition workflow state.
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var (header, company) = await GetHeaderWithCompanyAsync(config, token, requisitionId, null, cancellationToken);

        var url = $"{config.EnvironmentUrl}/api/services/IntwoPulsePRServiceGroup/IntwoPulsePRService/submitToWorkflow";
        var body = new
        {
            requisitionRecId = header.RecId ?? requisitionId,
            comment,
        };

        using var httpRequest = CreateRequest(HttpMethod.Post, url, token);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<WorkflowServiceResponse>(JsonOptions, cancellationToken);
        return new WorkflowActionResultDto(
            requisitionId,
            result?.WorkflowInstanceId,
            PrWorkflowStatusMapper.FromD365(result?.Status),
            result?.Message ?? "Submitted to workflow.");
    }

    public async Task<WorkflowActionResultDto> TakeWorkflowActionAsync(
        string requisitionId,
        PrWorkflowAction action,
        string? comment,
        CancellationToken cancellationToken)
    {
        // TODO: Deploy IntwoPulsePRServiceGroup/IntwoPulsePRService to each customer D365 environment
        // before enabling approve/reject/recall/delegate in production.
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);

        var url = $"{config.EnvironmentUrl}/api/services/IntwoPulsePRServiceGroup/IntwoPulsePRService/takeAction";
        var body = new
        {
            requisitionRecId = requisitionId,
            action = action.ToString(),
            comment,
        };

        using var httpRequest = CreateRequest(HttpMethod.Post, url, token);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<WorkflowServiceResponse>(JsonOptions, cancellationToken);
        return new WorkflowActionResultDto(
            requisitionId,
            result?.WorkflowInstanceId,
            PrWorkflowStatusMapper.FromD365(result?.Status),
            result?.Message ?? $"{action} completed.");
    }

    private async Task<DynamicsTenantConfig> ResolveConfigAsync(CancellationToken cancellationToken)
    {
        if (tenant.CustomerId is null)
        {
            throw new InvalidOperationException("The current user is not assigned to a customer.");
        }

        return await tenants.GetDynamicsConfigAsync(tenant.CustomerId.Value, cancellationToken);
    }

    private async Task<string> AcquireTokenAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var assertion = userAssertion.GetUserAssertion()
            ?? throw new InvalidOperationException("No bearer token is available for On-Behalf-Of exchange.");

        var userOid = tenant.EntraObjectId
            ?? throw new InvalidOperationException("The current token is missing the oid claim.");

        return await obo.AcquireForD365Async(assertion, customerId, userOid, cancellationToken);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string token, string? company = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(company))
        {
            request.Headers.TryAddWithoutValidation("Company", company);
        }

        return request;
    }

    private static string? ResolveCompany(string? legalEntity, DynamicsTenantConfig config)
    {
        if (!string.IsNullOrWhiteSpace(legalEntity))
        {
            return legalEntity.Trim();
        }

        return string.IsNullOrWhiteSpace(config.DefaultLegalEntity)
            ? null
            : config.DefaultLegalEntity.Trim();
    }

    private static string RequireCompany(string? legalEntity, DynamicsTenantConfig config)
    {
        var company = ResolveCompany(legalEntity, config);
        if (string.IsNullOrWhiteSpace(company))
        {
            throw new InvalidOperationException(
                "Unable to determine legal entity. Pass LegalEntity from the purchase requisition, configure DefaultLegalEntity for the customer, or ensure the requisition has a DataAreaId.");
        }

        return company;
    }

    private async Task<(PurchaseRequisitionHeaderOData Header, string Company)> GetHeaderWithCompanyAsync(
        DynamicsTenantConfig config,
        string token,
        string requisitionId,
        string? legalEntityHint,
        CancellationToken cancellationToken)
    {
        var lookupCompany = ResolveCompany(legalEntityHint, config) ?? ResolveCompany(null, config);
        var header = await GetHeaderAsync(config, token, requisitionId, lookupCompany, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");

        var company = await ResolveCompanyForRequisitionAsync(
            config,
            token,
            requisitionId,
            header,
            legalEntityHint,
            cancellationToken);

        return (header, company);
    }

    private async Task<string> ResolveCompanyForRequisitionAsync(
        DynamicsTenantConfig config,
        string token,
        string requisitionId,
        PurchaseRequisitionHeaderOData header,
        string? legalEntityHint,
        CancellationToken cancellationToken)
    {
        var company = ResolveCompany(legalEntityHint, config)
            ?? ResolveCompany(header.DataAreaId, config)
            ?? ResolveCompany(header.LegalEntityId, config)
            ?? ResolveCompany(header.BuyingLegalEntityId, config);

        if (string.IsNullOrWhiteSpace(company))
        {
            company = await GetHeaderDataAreaIdAsync(config, token, requisitionId, cancellationToken);
        }

        return RequireCompany(company, config);
    }

    private async Task<string?> GetHeaderDataAreaIdAsync(
        DynamicsTenantConfig config,
        string token,
        string requisitionId,
        CancellationToken cancellationToken)
    {
        var escaped = ODataFilter.Escape(requisitionId);
        var filter = $"RequisitionNumber eq '{escaped}'";
        var urls = new[]
        {
            $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders?$filter={Uri.EscapeDataString(filter)}&$top=1&cross-company=true",
            $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders(RequisitionNumber='{escaped}')?cross-company=true",
        };

        foreach (var url in urls)
        {
            using var request = CreateRequest(HttpMethod.Get, url, token);
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                continue;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var areaId = TryReadDataAreaIdFromJson(json);
            if (!string.IsNullOrWhiteSpace(areaId))
            {
                return areaId;
            }
        }

        return null;
    }

    private static string? TryReadDataAreaIdFromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                var areaId = ReadDataAreaFromElement(item);
                if (!string.IsNullOrWhiteSpace(areaId))
                {
                    return areaId;
                }
            }

            return null;
        }

        return ReadDataAreaFromElement(root);
    }

    private static string? ReadDataAreaFromElement(JsonElement item)
    {
        foreach (var propertyName in new[]
        {
            "dataAreaId",
            "DataAreaId",
            "legalEntityId",
            "LegalEntityId",
            "buyingLegalEntityId",
            "BuyingLegalEntityId",
        })
        {
            if (item.TryGetProperty(propertyName, out var property)
                && property.ValueKind == JsonValueKind.String)
            {
                var value = property.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static string BuildHeaderUrl(DynamicsTenantConfig config, string requisitionNumber) =>
        $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders(RequisitionNumber='{ODataFilter.Escape(requisitionNumber)}')";

    private static bool EmailMatches(SystemUserOData user, string email) =>
        string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(user.Alias, email, StringComparison.OrdinalIgnoreCase);

    private static bool IsUserEnabled(SystemUserOData user) => user.Enabled == true;

    private async Task<PurchaseRequisitionHeaderOData?> GetHeaderAsync(
        DynamicsTenantConfig config,
        string token,
        string id,
        string? company,
        CancellationToken cancellationToken)
    {
        var filter = $"RequisitionNumber eq '{ODataFilter.Escape(id)}'";
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders?$filter={Uri.EscapeDataString(filter)}&$top=1";

        using var request = CreateRequest(HttpMethod.Get, url, token, company);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var doc = await response.Content.ReadFromJsonAsync<ODataList<PurchaseRequisitionHeaderOData>>(JsonOptions, cancellationToken);
        return doc?.Value.FirstOrDefault();
    }

    private async Task<PurchaseRequisitionLineOData?> GetLineAsync(
        DynamicsTenantConfig config,
        string token,
        string lineId,
        CancellationToken cancellationToken)
    {
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines(RecId={lineId})";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PurchaseRequisitionLineOData>(JsonOptions, cancellationToken);
    }

    private async Task<IReadOnlyList<PurchaseRequisitionLineDto>> ListLinesInternalAsync(
        DynamicsTenantConfig config,
        string token,
        string? requisitionNumber,
        string? company,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requisitionNumber))
        {
            return [];
        }

        var filter = $"RequisitionNumber eq '{ODataFilter.Escape(requisitionNumber)}'";
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines?$filter={Uri.EscapeDataString(filter)}";

        using var request = CreateRequest(HttpMethod.Get, url, token, company);
        using var response = await http.SendAsync(request, cancellationToken);
        await EnsureD365SuccessAsync(response, cancellationToken);

        var doc = await response.Content.ReadFromJsonAsync<ODataList<PurchaseRequisitionLineOData>>(JsonOptions, cancellationToken);
        return doc?.Value.Select(MapLine).OrderBy(l => l.LineNumber).ToList() ?? [];
    }

    private static string? CombineJustificationAndNotes(string? justification, string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return justification;
        }

        if (string.IsNullOrWhiteSpace(justification))
        {
            return notes;
        }

        return $"{justification.Trim()}\n\n{notes.Trim()}";
    }

    private static Dictionary<string, object?> BuildHeaderWriteBody(
        DateOnly? deliveryDate,
        string? justification)
    {
        var body = new Dictionary<string, object?>
        {
            ["RequisitionPurpose"] = "Consumption",
        };

        if (deliveryDate.HasValue)
        {
            body["DefaultRequestedDate"] = ToODataDateTimeOffset(deliveryDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(justification))
        {
            body["RequisitionName"] = justification;
            body["DefaultBusinessJustificationDetails"] = justification;
        }

        return body;
    }

    private static DateTimeOffset ToODataDateTimeOffset(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private static Dictionary<string, object?> BuildLineWriteBody(
        string requisitionNumber,
        string company,
        int requisitionLineNumber,
        CreatePurchaseRequisitionLineRequest request)
    {
        var body = new Dictionary<string, object?>
        {
            ["RequisitionNumber"] = requisitionNumber,
            ["RequisitionLineNumber"] = requisitionLineNumber,
            ["BuyingLegalEntityId"] = company,
            ["LineType"] = "Category",
            ["ProcurementProductCategoryName"] = request.Category,
            ["ProductName"] = request.Description,
            ["LineDescription"] = request.Description,
            ["RequestedPurchaseQuantity"] = request.Quantity,
            ["PurchaseUnitSymbol"] = request.Unit,
            ["PurchasePrice"] = request.UnitPrice,
            ["PurchasePriceQuantity"] = 1m,
        };

        if (!string.IsNullOrWhiteSpace(request.Vendor))
        {
            body["VendorAccountNumber"] = request.Vendor;
        }

        if (!string.IsNullOrWhiteSpace(request.DeliveryAddress))
        {
            body["DeliveryAddressName"] = request.DeliveryAddress;
        }

        return body;
    }

    private static string? ResolveJustification(PurchaseRequisitionHeaderOData header) =>
        header.RequisitionName
        ?? header.PurchReqName
        ?? header.DefaultBusinessJustificationDetails
        ?? header.BusinessJustificationDetails;

    private static string? ResolveRequesterPersonnelNumber(PurchaseRequisitionHeaderOData header) =>
        header.RequesterPersonnelNumber
        ?? header.PreparerPersonnelNumber
        ?? header.SubmittedBy;

    private static string ResolveRequester(PurchaseRequisitionHeaderOData header) =>
        ResolveRequesterPersonnelNumber(header) ?? string.Empty;

    private async Task<string> ResolveRequesterDisplayNameAsync(
        DynamicsTenantConfig config,
        string token,
        PurchaseRequisitionHeaderOData header,
        CancellationToken cancellationToken)
    {
        var personnelNumber = ResolveRequesterPersonnelNumber(header);
        if (string.IsNullOrWhiteSpace(personnelNumber))
        {
            return string.Empty;
        }

        var workerName = await ResolveWorkerNameAsync(config, token, personnelNumber, cancellationToken);
        return string.IsNullOrWhiteSpace(workerName) ? personnelNumber : workerName;
    }

    private async Task<string?> ResolveWorkerNameAsync(
        DynamicsTenantConfig config,
        string token,
        string personnelNumber,
        CancellationToken cancellationToken)
    {
        var escaped = ODataFilter.Escape(personnelNumber);
        var filter = $"PersonnelNumber eq '{escaped}'";
        var url =
            $"{config.EnvironmentUrl}/data/Workers?$filter={Uri.EscapeDataString(filter)}&$select=PersonnelNumber,Name,KnownAs&$top=1";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var doc = await response.Content.ReadFromJsonAsync<ODataList<WorkerOData>>(JsonOptions, cancellationToken);
        var worker = doc?.Value.FirstOrDefault();
        if (worker is null)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(worker.Name) ? worker.KnownAs : worker.Name;
    }

    private static DateOnly? ResolveRequestedDate(PurchaseRequisitionHeaderOData header)
    {
        var date = header.DefaultRequestedDate
            ?? header.TransDate
            ?? header.SubmittedDateTime
            ?? header.CreatedDateTime
            ?? header.RequiredDate;
        return date.HasValue ? DateOnly.FromDateTime(date.Value) : null;
    }

    private static PurchaseRequisitionSummaryDto MapSummary(
        PurchaseRequisitionHeaderOData header,
        string? company = null) =>
        new(
            header.RequisitionNumber ?? string.Empty,
            header.RequisitionNumber ?? string.Empty,
            ResolveRequester(header),
            company ?? header.DataAreaId ?? header.LegalEntityId ?? header.BuyingLegalEntityId ?? string.Empty,
            PrWorkflowStatusMapper.FromD365(header.RequisitionStatus),
            header.RequisitionTotalAmount ?? 0,
            header.CurrencyCode ?? string.Empty,
            ResolveRequestedDate(header),
            ResolveJustification(header),
            null);

    private static PurchaseRequisitionDto MapDetail(
        PurchaseRequisitionHeaderOData header,
        IReadOnlyList<PurchaseRequisitionLineDto> lines,
        string? company = null) =>
        new(
            header.RequisitionNumber ?? string.Empty,
            header.RequisitionNumber ?? string.Empty,
            ResolveRequester(header),
            company ?? header.DataAreaId ?? header.LegalEntityId ?? header.BuyingLegalEntityId ?? string.Empty,
            header.CurrencyCode ?? string.Empty,
            ResolveRequestedDate(header),
            ResolveJustification(header),
            PrWorkflowStatusMapper.FromD365(header.RequisitionStatus),
            header.RequisitionTotalAmount ?? lines.Sum(l => l.Amount),
            header.Notes,
            lines);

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

    private static int ResolveLineNumber(PurchaseRequisitionLineOData line) =>
        line.RequisitionLineNumber != 0 ? line.RequisitionLineNumber : line.LineNumber;

    private static PurchaseRequisitionLineDto MapLine(PurchaseRequisitionLineOData line)
    {
        var lineNumber = ResolveLineNumber(line);
        var quantity = line.RequestedPurchaseQuantity != 0 ? line.RequestedPurchaseQuantity : line.Quantity;
        var unitPrice = line.PurchasePrice != 0 ? line.PurchasePrice : line.UnitPrice;
        return new(
            line.RecId ?? lineNumber.ToString(CultureInfo.InvariantCulture),
            lineNumber,
            line.ProcurementProductCategoryName ?? line.ProcurementCategoryName ?? string.Empty,
            line.LineDescription ?? string.Empty,
            quantity,
            line.PurchaseUnitSymbol ?? line.UnitSymbol ?? string.Empty,
            unitPrice,
            line.LineAmount > 0 ? line.LineAmount : quantity * unitPrice,
            line.VendorAccountNumber,
            line.DeliveryAddressName,
            line.BuyingLegalEntityId,
            null);
    }

    private sealed class WorkflowServiceResponse
    {
        public string? WorkflowInstanceId { get; set; }

        public string? Status { get; set; }

        public string? Message { get; set; }
    }
}

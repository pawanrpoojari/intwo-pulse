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
        var filter = $"Email eq '{ODataFilter.Escape(user.Email)}'";
        var url = $"{config.EnvironmentUrl}/data/SystemUsers?$filter={Uri.EscapeDataString(filter)}&$select=Email,Enable&$top=1";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var doc = await response.Content.ReadFromJsonAsync<ODataList<SystemUserOData>>(JsonOptions, cancellationToken);
        return doc?.Value.Any(u =>
            string.Equals(u.Email, user.Email, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(u.Enable, "Yes", StringComparison.OrdinalIgnoreCase)) == true;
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
        if (!string.IsNullOrWhiteSpace(status))
        {
            filters.Add($"RequisitionStatus eq Microsoft.Dynamics.DataEntities.PurchReqRequisitionStatus'{ODataFilter.Escape(status)}'");
        }

        if (!string.IsNullOrWhiteSpace(legalEntity))
        {
            filters.Add($"LegalEntityId eq '{ODataFilter.Escape(legalEntity)}'");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var escaped = ODataFilter.Escape(search);
            filters.Add($"(contains(RequisitionNumber,'{escaped}') or contains(RequisitionerName,'{escaped}'))");
        }

        var filterClause = filters.Count > 0 ? $"&$filter={Uri.EscapeDataString(string.Join(" and ", filters))}" : string.Empty;
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders?$select=RecId,RequisitionNumber,RequisitionStatus,RequisitionerName,LegalEntityId,CurrencyCode,RequestedDate,TotalAmount,BusinessJustification{filterClause}&$orderby=RequisitionNumber desc";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var doc = await response.Content.ReadFromJsonAsync<ODataList<PurchaseRequisitionHeaderOData>>(JsonOptions, cancellationToken);
        return doc?.Value.Select(MapSummary).ToList() ?? [];
    }

    public async Task<PurchaseRequisitionDto?> GetPurchaseRequisitionAsync(string id, CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var header = await GetHeaderAsync(config, token, id, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var lines = await ListLinesInternalAsync(config, token, id, cancellationToken);
        return MapDetail(header, lines);
    }

    public async Task<PurchaseRequisitionDto> CreatePurchaseRequisitionAsync(
        CreatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);

        var body = new
        {
            LegalEntityId = request.LegalEntity,
            CurrencyCode = request.Currency,
            RequestedDate = request.DeliveryDate?.ToDateTime(TimeOnly.MinValue),
            BusinessJustification = request.Justification,
            Notes = request.Notes,
            RequisitionStatus = "Draft",
        };

        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders";
        using var httpRequest = CreateRequest(HttpMethod.Post, url, token);
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<PurchaseRequisitionHeaderOData>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("D365 returned an empty response when creating a purchase requisition.");

        return MapDetail(created, []);
    }

    public async Task<PurchaseRequisitionDto> UpdatePurchaseRequisitionAsync(
        string id,
        UpdatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var header = await GetHeaderAsync(config, token, id, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase requisition '{id}' was not found.");

        var patch = new Dictionary<string, object?>();
        if (request.LegalEntity is not null)
        {
            patch["LegalEntityId"] = request.LegalEntity;
        }

        if (request.Currency is not null)
        {
            patch["CurrencyCode"] = request.Currency;
        }

        if (request.DeliveryDate.HasValue)
        {
            patch["RequestedDate"] = request.DeliveryDate.Value.ToDateTime(TimeOnly.MinValue);
        }

        if (request.Justification is not null)
        {
            patch["BusinessJustification"] = request.Justification;
        }

        if (request.Notes is not null)
        {
            patch["Notes"] = request.Notes;
        }

        var recId = header.RecId ?? id;
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders(RecId={recId})";
        using var httpRequest = CreateRequest(HttpMethod.Patch, url, token);
        httpRequest.Content = JsonContent.Create(patch, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var lines = await ListLinesInternalAsync(config, token, id, cancellationToken);
        var refreshed = await GetHeaderAsync(config, token, id, cancellationToken) ?? header;
        return MapDetail(refreshed, lines);
    }

    public async Task<IReadOnlyList<PurchaseRequisitionLineDto>> ListLinesAsync(
        string requisitionId,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        return await ListLinesInternalAsync(config, token, requisitionId, cancellationToken);
    }

    public async Task<PurchaseRequisitionLineDto> AddLineAsync(
        string requisitionId,
        CreatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var header = await GetHeaderAsync(config, token, requisitionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");

        var body = new
        {
            RequisitionNumber = header.RequisitionNumber,
            ProcurementCategoryName = request.Category,
            LineDescription = request.Description,
            Quantity = request.Quantity,
            UnitSymbol = request.Unit,
            UnitPrice = request.UnitPrice,
            VendorAccountNumber = request.Vendor,
            DeliveryAddressName = request.DeliveryAddress,
        };

        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines";
        using var httpRequest = CreateRequest(HttpMethod.Post, url, token);
        httpRequest.Content = JsonContent.Create(body, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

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

        var patch = new Dictionary<string, object?>();
        if (request.Category is not null)
        {
            patch["ProcurementCategoryName"] = request.Category;
        }

        if (request.Description is not null)
        {
            patch["LineDescription"] = request.Description;
        }

        if (request.Quantity.HasValue)
        {
            patch["Quantity"] = request.Quantity.Value;
        }

        if (request.Unit is not null)
        {
            patch["UnitSymbol"] = request.Unit;
        }

        if (request.UnitPrice.HasValue)
        {
            patch["UnitPrice"] = request.UnitPrice.Value;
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
        using var httpRequest = CreateRequest(HttpMethod.Patch, url, token);
        httpRequest.Content = JsonContent.Create(patch, options: JsonOptions);

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var line = await GetLineAsync(config, token, lineId, cancellationToken)
            ?? throw new KeyNotFoundException($"Line '{lineId}' was not found on requisition '{requisitionId}'.");

        return MapLine(line);
    }

    public async Task DeleteLineAsync(string requisitionId, string lineId, CancellationToken cancellationToken)
    {
        var config = await ResolveConfigAsync(cancellationToken);
        var token = await AcquireTokenAsync(config.CustomerId, cancellationToken);
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines(RecId={lineId})";

        using var httpRequest = CreateRequest(HttpMethod.Delete, url, token);
        using var response = await http.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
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
        var header = await GetHeaderAsync(config, token, requisitionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");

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

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, string token)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private async Task<PurchaseRequisitionHeaderOData?> GetHeaderAsync(
        DynamicsTenantConfig config,
        string token,
        string id,
        CancellationToken cancellationToken)
    {
        var filter = $"RecId eq {id} or RequisitionNumber eq '{ODataFilter.Escape(id)}'";
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionHeaders?$filter={Uri.EscapeDataString(filter)}&$top=1";

        using var request = CreateRequest(HttpMethod.Get, url, token);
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
        string requisitionId,
        CancellationToken cancellationToken)
    {
        var header = await GetHeaderAsync(config, token, requisitionId, cancellationToken);
        if (header?.RequisitionNumber is null)
        {
            return [];
        }

        var filter = $"RequisitionNumber eq '{ODataFilter.Escape(header.RequisitionNumber)}'";
        var url = $"{config.EnvironmentUrl}/data/PurchaseRequisitionLines?$filter={Uri.EscapeDataString(filter)}&$orderby=LineNumber";

        using var request = CreateRequest(HttpMethod.Get, url, token);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var doc = await response.Content.ReadFromJsonAsync<ODataList<PurchaseRequisitionLineOData>>(JsonOptions, cancellationToken);
        return doc?.Value.Select(MapLine).ToList() ?? [];
    }

    private static PurchaseRequisitionSummaryDto MapSummary(PurchaseRequisitionHeaderOData header) =>
        new(
            header.RecId ?? header.RequisitionNumber ?? string.Empty,
            header.RequisitionNumber ?? string.Empty,
            header.RequisitionerName ?? string.Empty,
            header.LegalEntityId ?? string.Empty,
            PrWorkflowStatusMapper.FromD365(header.RequisitionStatus),
            header.TotalAmount ?? 0,
            header.CurrencyCode ?? string.Empty,
            header.RequestedDate.HasValue ? DateOnly.FromDateTime(header.RequestedDate.Value) : null,
            header.BusinessJustification,
            null);

    private static PurchaseRequisitionDto MapDetail(
        PurchaseRequisitionHeaderOData header,
        IReadOnlyList<PurchaseRequisitionLineDto> lines) =>
        new(
            header.RecId ?? header.RequisitionNumber ?? string.Empty,
            header.RequisitionNumber ?? string.Empty,
            header.RequisitionerName ?? string.Empty,
            header.LegalEntityId ?? string.Empty,
            header.CurrencyCode ?? string.Empty,
            header.RequestedDate.HasValue ? DateOnly.FromDateTime(header.RequestedDate.Value) : null,
            header.BusinessJustification,
            PrWorkflowStatusMapper.FromD365(header.RequisitionStatus),
            lines.Sum(l => l.Amount),
            header.Notes,
            lines);

    private static PurchaseRequisitionLineDto MapLine(PurchaseRequisitionLineOData line) =>
        new(
            line.RecId ?? line.LineNumber.ToString(CultureInfo.InvariantCulture),
            line.LineNumber,
            line.ProcurementCategoryName ?? string.Empty,
            line.LineDescription ?? string.Empty,
            line.Quantity,
            line.UnitSymbol ?? string.Empty,
            line.UnitPrice,
            line.LineAmount > 0 ? line.LineAmount : line.Quantity * line.UnitPrice,
            line.VendorAccountNumber,
            line.DeliveryAddressName,
            null);

    private sealed class WorkflowServiceResponse
    {
        public string? WorkflowInstanceId { get; set; }

        public string? Status { get; set; }

        public string? Message { get; set; }
    }
}

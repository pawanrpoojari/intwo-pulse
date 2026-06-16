using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Infrastructure.Dynamics;

internal sealed class ODataList<T>
{
    public List<T> Value { get; set; } = [];
}

internal sealed class SystemUserOData
{
    public string? Email { get; set; }

    public string Enable { get; set; } = "No";
}

internal sealed class PurchaseRequisitionHeaderOData
{
    public string? RecId { get; set; }

    public string? RequisitionNumber { get; set; }

    public string? RequisitionStatus { get; set; }

    public string? RequisitionerName { get; set; }

    public string? LegalEntityId { get; set; }

    public string? CurrencyCode { get; set; }

    public DateTime? RequestedDate { get; set; }

    public string? BusinessJustification { get; set; }

    public string? Notes { get; set; }

    public decimal? TotalAmount { get; set; }
}

internal sealed class PurchaseRequisitionLineOData
{
    public string? RecId { get; set; }

    public string? RequisitionNumber { get; set; }

    public int LineNumber { get; set; }

    public string? ProcurementCategoryName { get; set; }

    public string? LineDescription { get; set; }

    public decimal Quantity { get; set; }

    public string? UnitSymbol { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineAmount { get; set; }

    public string? VendorAccountNumber { get; set; }

    public string? DeliveryAddressName { get; set; }
}

internal sealed class ProcurementCategoryOData
{
    public string? FriendlyName { get; set; }

    public string? Name { get; set; }
}

internal sealed class UnitOfMeasureOData
{
    public string? Symbol { get; set; }

    public string? Description { get; set; }
}

internal sealed class CurrencyOData
{
    public string? CurrencyCode { get; set; }

    public string? Name { get; set; }
}

internal sealed class VendorOData
{
    public string? VendorAccountNumber { get; set; }

    public string? VendorOrganizationName { get; set; }
}

internal static class ODataFilter
{
    public static string Escape(string value) => value.Replace("'", "''", StringComparison.Ordinal);
}

internal static class PrWorkflowStatusMapper
{
    public static PrWorkflowStatus FromD365(string? status) => status?.ToLowerInvariant() switch
    {
        "draft" => PrWorkflowStatus.Draft,
        "submitted" => PrWorkflowStatus.Submitted,
        "inreview" or "in review" or "pending approval" => PrWorkflowStatus.InReview,
        "approved" => PrWorkflowStatus.Approved,
        "rejected" => PrWorkflowStatus.Rejected,
        _ => PrWorkflowStatus.Draft,
    };

    public static string ToD365(PrWorkflowStatus status) => status switch
    {
        PrWorkflowStatus.Draft => "Draft",
        PrWorkflowStatus.Submitted => "Submitted",
        PrWorkflowStatus.InReview => "InReview",
        PrWorkflowStatus.Approved => "Approved",
        PrWorkflowStatus.Rejected => "Rejected",
        _ => "Draft",
    };
}

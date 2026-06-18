using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Infrastructure.Dynamics;

internal sealed class ODataList<T>
{
    public List<T> Value { get; set; } = [];
}

internal sealed class SystemUserOData
{
    public string? Alias { get; set; }

    public string? Email { get; set; }

    public bool? Enabled { get; set; }
}

internal sealed class PurchaseRequisitionHeaderOData
{
    public string? RecId { get; set; }

    public string? RequisitionNumber { get; set; }

    public string? RequisitionName { get; set; }

    public string? RequisitionStatus { get; set; }

    public string? PreparerPersonnelNumber { get; set; }

    public string? RequesterPersonnelNumber { get; set; }

    public string? CreatedBy { get; set; }

    public string? DataAreaId { get; set; }

    public string? LegalEntityId { get; set; }

    public string? BuyingLegalEntityId { get; set; }

    public string? CurrencyCode { get; set; }

    public DateTime? CreatedDateTime { get; set; }

    public DateTime? TransDate { get; set; }

    public DateTime? SubmittedDateTime { get; set; }

    public DateTime? DefaultRequestedDate { get; set; }

    public DateTime? RequiredDate { get; set; }

    public string? SubmittedBy { get; set; }

    public string? PurchReqName { get; set; }

    public string? DefaultBusinessJustificationDetails { get; set; }

    public string? BusinessJustificationDetails { get; set; }

    public decimal? RequisitionTotalAmount { get; set; }

    public string? Notes { get; set; }
}

internal sealed class PurchaseRequisitionLineOData
{
    public string? RecId { get; set; }

    public string? RequisitionNumber { get; set; }

    public int LineNumber { get; set; }

    public int RequisitionLineNumber { get; set; }

    public string? ProcurementProductCategoryName { get; set; }

    public string? ProcurementCategoryName { get; set; }

    public string? LineDescription { get; set; }

    public decimal RequestedPurchaseQuantity { get; set; }

    public decimal Quantity { get; set; }

    public string? PurchaseUnitSymbol { get; set; }

    public string? UnitSymbol { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineAmount { get; set; }

    public string? VendorAccountNumber { get; set; }

    public string? DeliveryAddressName { get; set; }

    public string? BuyingLegalEntityId { get; set; }

    public string? RequisitionerPersonnelNumber { get; set; }
}

internal sealed class WorkerOData
{
    public string? PersonnelNumber { get; set; }

    public string? Name { get; set; }

    public string? KnownAs { get; set; }
}

internal sealed class ProcurementCategoryOData
{
    public string? ProductCategoryHierarchyName { get; set; }

    public string? CategoryName { get; set; }

    public string? FriendlyCategoryName { get; set; }
}

internal sealed class UnitOfMeasureOData
{
    public string? UnitSymbol { get; set; }

    public string? UnitDescription { get; set; }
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
        "approved" or "closed" => PrWorkflowStatus.Approved,
        "rejected" or "cancelled" or "canceled" => PrWorkflowStatus.Rejected,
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

    public static PrWorkflowStatus? TryParseApiStatus(string status) => status.ToLowerInvariant() switch
    {
        "draft" => PrWorkflowStatus.Draft,
        "submitted" => PrWorkflowStatus.Submitted,
        "inreview" => PrWorkflowStatus.InReview,
        "approved" => PrWorkflowStatus.Approved,
        "rejected" => PrWorkflowStatus.Rejected,
        _ => null,
    };

    public static bool MatchesApiStatusFilter(PrWorkflowStatus filter, PrWorkflowStatus actual) =>
        filter == actual
        || (filter == PrWorkflowStatus.Submitted && actual == PrWorkflowStatus.InReview);
}

using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Application.Dtos;

public sealed record PurchaseRequisitionSummaryDto(
    string Id,
    string RequisitionNumber,
    string Requester,
    string LegalEntity,
    PrWorkflowStatus WorkflowStatus,
    decimal TotalAmount,
    string Currency,
    DateOnly? DeliveryDate,
    string? Description,
    string? Vendor);

public sealed record FinancialDimensionsDto(
    string? CostCenter,
    string? Department,
    string? Project);

public sealed record PurchaseRequisitionLineDto(
    string Id,
    int LineNumber,
    string Category,
    string Description,
    decimal Quantity,
    string Unit,
    decimal UnitPrice,
    decimal Amount,
    string? Vendor,
    string? DeliveryAddress,
    string? BuyingLegalEntity,
    FinancialDimensionsDto? FinancialDimensions);

public sealed record PurchaseRequisitionDto(
    string Id,
    string RequisitionNumber,
    string Requester,
    string LegalEntity,
    string Currency,
    DateOnly? DeliveryDate,
    string? Justification,
    PrWorkflowStatus WorkflowStatus,
    decimal TotalAmount,
    string? Notes,
    IReadOnlyList<PurchaseRequisitionLineDto> Lines);

public sealed record CreatePurchaseRequisitionRequest(
    string? LegalEntity,
    string Currency,
    DateOnly? DeliveryDate,
    string? Justification,
    string? Notes);

public sealed record UpdatePurchaseRequisitionRequest(
    string? LegalEntity,
    string? Currency,
    DateOnly? DeliveryDate,
    string? Justification,
    string? Notes);

public sealed record CreatePurchaseRequisitionLineRequest(
    string Category,
    string Description,
    decimal Quantity,
    string Unit,
    decimal UnitPrice,
    string? LegalEntity,
    string? Vendor,
    string? DeliveryAddress,
    FinancialDimensionsDto? FinancialDimensions);

public sealed record UpdatePurchaseRequisitionLineRequest(
    string? Category,
    string? Description,
    decimal? Quantity,
    string? Unit,
    decimal? UnitPrice,
    string? LegalEntity,
    string? Vendor,
    string? DeliveryAddress,
    FinancialDimensionsDto? FinancialDimensions);

public sealed record WorkflowActionRequest(
    PrWorkflowAction Action,
    string? Comment);

public sealed record WorkflowActionResultDto(
    string RequisitionId,
    string? WorkflowInstanceId,
    PrWorkflowStatus WorkflowStatus,
    string Message);

public sealed record ProcurementCategoryDto(string Code, string Name);

public sealed record UnitOfMeasureDto(string Code, string Name);

public sealed record CurrencyDto(string Code, string Name);

public sealed record VendorDto(string Code, string Name);

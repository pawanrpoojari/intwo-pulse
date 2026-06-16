using IntwoPulse.Application.Dtos;
using IntwoPulse.Domain.Entities;
using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Application.Abstractions;

public interface ID365Client
{
    Task<bool> IsUserActiveAsync(User user, CancellationToken cancellationToken);

    Task<IReadOnlyList<PurchaseRequisitionSummaryDto>> ListPurchaseRequisitionsAsync(
        string? status,
        string? search,
        string? legalEntity,
        CancellationToken cancellationToken);

    Task<PurchaseRequisitionDto?> GetPurchaseRequisitionAsync(string id, CancellationToken cancellationToken);

    Task<PurchaseRequisitionDto> CreatePurchaseRequisitionAsync(
        CreatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken);

    Task<PurchaseRequisitionDto> UpdatePurchaseRequisitionAsync(
        string id,
        UpdatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PurchaseRequisitionLineDto>> ListLinesAsync(
        string requisitionId,
        CancellationToken cancellationToken);

    Task<PurchaseRequisitionLineDto> AddLineAsync(
        string requisitionId,
        CreatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken);

    Task<PurchaseRequisitionLineDto> UpdateLineAsync(
        string requisitionId,
        string lineId,
        UpdatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken);

    Task DeleteLineAsync(string requisitionId, string lineId, CancellationToken cancellationToken);

    Task<WorkflowActionResultDto> SubmitToWorkflowAsync(
        string requisitionId,
        string? comment,
        CancellationToken cancellationToken);

    Task<WorkflowActionResultDto> TakeWorkflowActionAsync(
        string requisitionId,
        PrWorkflowAction action,
        string? comment,
        CancellationToken cancellationToken);
}

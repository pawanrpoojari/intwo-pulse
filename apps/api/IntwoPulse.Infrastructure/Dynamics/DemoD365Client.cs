using System.Collections.Concurrent;
using IntwoPulse.Application.Abstractions;
using IntwoPulse.Application.Dtos;
using IntwoPulse.Domain.Enums;

namespace IntwoPulse.Infrastructure.Dynamics;

public sealed class DemoPurchaseRequisitionStore
{
    private readonly ConcurrentDictionary<string, DemoRequisition> _requisitions = new(StringComparer.OrdinalIgnoreCase);
    private int _nextNumber = 124;

    public DemoPurchaseRequisitionStore()
    {
        Seed();
    }

    public IEnumerable<DemoRequisition> All => _requisitions.Values;

    public bool TryGet(string id, out DemoRequisition requisition) =>
        _requisitions.TryGetValue(id, out requisition!);

    public DemoRequisition Add(DemoRequisition requisition)
    {
        _requisitions[requisition.Id] = requisition;
        return requisition;
    }

    public string NextRequisitionNumber()
    {
        var number = Interlocked.Increment(ref _nextNumber);
        return $"PR-{number:D6}";
    }

    private void Seed()
    {
        Add(new DemoRequisition
        {
            Id = "5637144576",
            RequisitionNumber = "PR-000123",
            Requester = "Pat Fernandes",
            LegalEntity = "USMF",
            Currency = "USD",
            DeliveryDate = new DateOnly(2026, 7, 1),
            Justification = "Q3 laptop refresh",
            WorkflowStatus = PrWorkflowStatus.Submitted,
            Notes = "Priority for engineering team.",
            WorkflowInstanceId = "WF-000123",
            Lines =
            [
                new DemoLine
                {
                    Id = "5637144580",
                    LineNumber = 1,
                    Category = "Computers",
                    Description = "Surface Laptop 7",
                    Quantity = 5,
                    Unit = "ea",
                    UnitPrice = 850.00m,
                    Vendor = "1001",
                    DeliveryAddress = "DXB-HQ",
                    BuyingLegalEntity = "USMF",
                    FinancialDimensions = new FinancialDimensionsDto("CC100", "IT", null),
                },
            ],
        });

        Add(new DemoRequisition
        {
            Id = "5637144577",
            RequisitionNumber = "PR-000122",
            Requester = "Pat Fernandes",
            LegalEntity = "USMF",
            Currency = "USD",
            DeliveryDate = new DateOnly(2026, 6, 30),
            Justification = "Office supplies replenishment",
            WorkflowStatus = PrWorkflowStatus.Draft,
            Notes = null,
            Lines =
            [
                new DemoLine
                {
                    Id = "5637144581",
                    LineNumber = 1,
                    Category = "Office supplies",
                    Description = "A4 paper reams",
                    Quantity = 20,
                    Unit = "ea",
                    UnitPrice = 12.50m,
                    Vendor = "2002",
                    DeliveryAddress = "DXB-HQ",
                    BuyingLegalEntity = "USMF",
                    FinancialDimensions = new FinancialDimensionsDto("CC200", "Admin", null),
                },
            ],
        });

        Add(new DemoRequisition
        {
            Id = "5637144578",
            RequisitionNumber = "PR-000121",
            Requester = "Pat Fernandes",
            LegalEntity = "USMF",
            Currency = "USD",
            DeliveryDate = new DateOnly(2026, 8, 15),
            Justification = "Server rack upgrade",
            WorkflowStatus = PrWorkflowStatus.InReview,
            Notes = "Awaiting IT director approval.",
            WorkflowInstanceId = "WF-000121",
            Lines =
            [
                new DemoLine
                {
                    Id = "5637144582",
                    LineNumber = 1,
                    Category = "Infrastructure",
                    Description = "42U server rack",
                    Quantity = 2,
                    Unit = "ea",
                    UnitPrice = 1200.00m,
                    Vendor = "3003",
                    DeliveryAddress = "DXB-DC",
                    BuyingLegalEntity = "USMF",
                    FinancialDimensions = new FinancialDimensionsDto("CC100", "IT", "PRJ-42"),
                },
            ],
        });
    }
}

public sealed class DemoRequisition
{
    public required string Id { get; init; }

    public required string RequisitionNumber { get; set; }

    public required string Requester { get; set; }

    public required string LegalEntity { get; set; }

    public required string Currency { get; set; }

    public DateOnly? DeliveryDate { get; set; }

    public string? Justification { get; set; }

    public PrWorkflowStatus WorkflowStatus { get; set; }

    public string? Notes { get; set; }

    public string? WorkflowInstanceId { get; set; }

    public List<DemoLine> Lines { get; init; } = [];

    public decimal TotalAmount => Lines.Sum(l => l.Amount);
}

public sealed class DemoLine
{
    public required string Id { get; set; }

    public int LineNumber { get; set; }

    public required string Category { get; set; }

    public required string Description { get; set; }

    public decimal Quantity { get; set; }

    public required string Unit { get; set; }

    public decimal UnitPrice { get; set; }

    public string? Vendor { get; set; }

    public string? DeliveryAddress { get; set; }

    public string? BuyingLegalEntity { get; set; }

    public FinancialDimensionsDto? FinancialDimensions { get; set; }

    public decimal Amount => Quantity * UnitPrice;
}

public sealed class DemoD365Client(DemoPurchaseRequisitionStore store) : ID365Client
{
    public Task<bool> IsUserActiveAsync(Domain.Entities.User user, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public Task<IReadOnlyList<PurchaseRequisitionSummaryDto>> ListPurchaseRequisitionsAsync(
        string? status,
        string? search,
        string? legalEntity,
        CancellationToken cancellationToken)
    {
        PrWorkflowStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<PrWorkflowStatus>(status, ignoreCase: true, out var parsed))
        {
            statusFilter = parsed;
        }

        var items = store.All.AsEnumerable();
        if (statusFilter.HasValue)
        {
            items = items.Where(r => r.WorkflowStatus == statusFilter.Value);
        }

        if (!string.IsNullOrWhiteSpace(legalEntity))
        {
            items = items.Where(r =>
                string.Equals(r.LegalEntity, legalEntity, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            items = items.Where(r =>
                r.RequisitionNumber.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.Requester.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (r.Justification?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var result = items
            .OrderByDescending(r => r.RequisitionNumber)
            .Select(MapSummary)
            .ToList();

        return Task.FromResult<IReadOnlyList<PurchaseRequisitionSummaryDto>>(result);
    }

    public Task<PurchaseRequisitionDto?> GetPurchaseRequisitionAsync(string id, CancellationToken cancellationToken)
    {
        if (!store.TryGet(id, out var requisition))
        {
            return Task.FromResult<PurchaseRequisitionDto?>(null);
        }

        return Task.FromResult<PurchaseRequisitionDto?>(MapDetail(requisition));
    }

    public Task<PurchaseRequisitionDto> CreatePurchaseRequisitionAsync(
        CreatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N")[..10];
        var requisition = new DemoRequisition
        {
            Id = id,
            RequisitionNumber = store.NextRequisitionNumber(),
            Requester = "Demo User",
            LegalEntity = request.LegalEntity ?? string.Empty,
            Currency = request.Currency,
            DeliveryDate = request.DeliveryDate,
            Justification = request.Justification,
            WorkflowStatus = PrWorkflowStatus.Draft,
            Notes = request.Notes,
        };

        store.Add(requisition);
        return Task.FromResult(MapDetail(requisition));
    }

    public Task<PurchaseRequisitionDto> UpdatePurchaseRequisitionAsync(
        string id,
        UpdatePurchaseRequisitionRequest request,
        CancellationToken cancellationToken)
    {
        if (!store.TryGet(id, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{id}' was not found.");
        }

        if (request.LegalEntity is not null)
        {
            requisition.LegalEntity = request.LegalEntity;
        }

        if (request.Currency is not null)
        {
            requisition.Currency = request.Currency;
        }

        if (request.DeliveryDate.HasValue)
        {
            requisition.DeliveryDate = request.DeliveryDate;
        }

        if (request.Justification is not null)
        {
            requisition.Justification = request.Justification;
        }

        if (request.Notes is not null)
        {
            requisition.Notes = request.Notes;
        }

        return Task.FromResult(MapDetail(requisition));
    }

    public Task<IReadOnlyList<PurchaseRequisitionLineDto>> ListLinesAsync(
        string requisitionId,
        CancellationToken cancellationToken)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        return Task.FromResult<IReadOnlyList<PurchaseRequisitionLineDto>>(requisition.Lines.Select(MapLine).ToList());
    }

    public Task<PurchaseRequisitionLineDto> AddLineAsync(
        string requisitionId,
        CreatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        var line = new DemoLine
        {
            Id = Guid.NewGuid().ToString("N")[..10],
            LineNumber = requisition.Lines.Count == 0 ? 1 : requisition.Lines.Max(l => l.LineNumber) + 1,
            Category = request.Category,
            Description = request.Description,
            Quantity = request.Quantity,
            Unit = request.Unit,
            UnitPrice = request.UnitPrice,
            Vendor = request.Vendor,
            DeliveryAddress = request.DeliveryAddress,
            BuyingLegalEntity = request.LegalEntity ?? requisition.LegalEntity,
            FinancialDimensions = request.FinancialDimensions,
        };

        requisition.Lines.Add(line);
        return Task.FromResult(MapLine(line));
    }

    public Task<PurchaseRequisitionLineDto> UpdateLineAsync(
        string requisitionId,
        string lineId,
        UpdatePurchaseRequisitionLineRequest request,
        CancellationToken cancellationToken)
    {
        var line = GetLine(requisitionId, lineId);

        if (request.Category is not null)
        {
            line.Category = request.Category;
        }

        if (request.Description is not null)
        {
            line.Description = request.Description;
        }

        if (request.Quantity.HasValue)
        {
            line.Quantity = request.Quantity.Value;
        }

        if (request.Unit is not null)
        {
            line.Unit = request.Unit;
        }

        if (request.UnitPrice.HasValue)
        {
            line.UnitPrice = request.UnitPrice.Value;
        }

        if (request.Vendor is not null)
        {
            line.Vendor = request.Vendor;
        }

        if (request.DeliveryAddress is not null)
        {
            line.DeliveryAddress = request.DeliveryAddress;
        }

        if (request.FinancialDimensions is not null)
        {
            line.FinancialDimensions = request.FinancialDimensions;
        }

        return Task.FromResult(MapLine(line));
    }

    public Task DeleteLineAsync(string requisitionId, string lineId, CancellationToken cancellationToken)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        var line = requisition.Lines.FirstOrDefault(l =>
            string.Equals(l.Id, lineId, StringComparison.OrdinalIgnoreCase));

        if (line is null)
        {
            throw new KeyNotFoundException($"Line '{lineId}' was not found on requisition '{requisitionId}'.");
        }

        requisition.Lines.Remove(line);
        return Task.CompletedTask;
    }

    public Task<WorkflowActionResultDto> SubmitToWorkflowAsync(
        string requisitionId,
        string? comment,
        CancellationToken cancellationToken)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        if (requisition.WorkflowStatus != PrWorkflowStatus.Draft)
        {
            throw new InvalidOperationException("Only draft requisitions can be submitted.");
        }

        requisition.WorkflowStatus = PrWorkflowStatus.Submitted;
        requisition.WorkflowInstanceId ??= $"WF-{requisition.RequisitionNumber.Replace("PR-", string.Empty, StringComparison.Ordinal)}";

        return Task.FromResult(new WorkflowActionResultDto(
            requisitionId,
            requisition.WorkflowInstanceId,
            requisition.WorkflowStatus,
            string.IsNullOrWhiteSpace(comment)
                ? "Submitted to workflow (demo mode)."
                : $"Submitted to workflow (demo mode): {comment}"));
    }

    public Task<WorkflowActionResultDto> TakeWorkflowActionAsync(
        string requisitionId,
        PrWorkflowAction action,
        string? comment,
        CancellationToken cancellationToken)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        requisition.WorkflowStatus = action switch
        {
            PrWorkflowAction.Approve => PrWorkflowStatus.Approved,
            PrWorkflowAction.Reject => PrWorkflowStatus.Rejected,
            PrWorkflowAction.Recall => PrWorkflowStatus.Draft,
            PrWorkflowAction.Delegate => PrWorkflowStatus.InReview,
            _ => requisition.WorkflowStatus,
        };

        return Task.FromResult(new WorkflowActionResultDto(
            requisitionId,
            requisition.WorkflowInstanceId,
            requisition.WorkflowStatus,
            $"{action} completed (demo mode).{(string.IsNullOrWhiteSpace(comment) ? string.Empty : " " + comment)}"));
    }

    private DemoLine GetLine(string requisitionId, string lineId)
    {
        if (!store.TryGet(requisitionId, out var requisition))
        {
            throw new KeyNotFoundException($"Purchase requisition '{requisitionId}' was not found.");
        }

        return requisition.Lines.FirstOrDefault(l =>
            string.Equals(l.Id, lineId, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Line '{lineId}' was not found on requisition '{requisitionId}'.");
    }

    private static PurchaseRequisitionSummaryDto MapSummary(DemoRequisition requisition) =>
        new(
            requisition.Id,
            requisition.RequisitionNumber,
            requisition.Requester,
            requisition.LegalEntity,
            requisition.WorkflowStatus,
            requisition.TotalAmount,
            requisition.Currency,
            requisition.DeliveryDate,
            requisition.Justification ?? requisition.Lines.FirstOrDefault()?.Description,
            requisition.Lines.FirstOrDefault()?.Vendor);

    private static PurchaseRequisitionDto MapDetail(DemoRequisition requisition) =>
        new(
            requisition.Id,
            requisition.RequisitionNumber,
            requisition.Requester,
            requisition.LegalEntity,
            requisition.Currency,
            requisition.DeliveryDate,
            requisition.Justification,
            requisition.WorkflowStatus,
            requisition.TotalAmount,
            requisition.Notes,
            requisition.Lines.Select(MapLine).ToList());

    private static PurchaseRequisitionLineDto MapLine(DemoLine line) =>
        new(
            line.Id,
            line.LineNumber,
            line.Category,
            line.Description,
            line.Quantity,
            line.Unit,
            line.UnitPrice,
            line.Amount,
            line.Vendor,
            line.DeliveryAddress,
            line.BuyingLegalEntity,
            line.FinancialDimensions);
}

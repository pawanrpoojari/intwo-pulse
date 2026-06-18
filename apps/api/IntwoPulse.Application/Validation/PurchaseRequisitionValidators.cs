using FluentValidation;
using IntwoPulse.Application.Dtos;

namespace IntwoPulse.Application.Validation;

public sealed class CreatePurchaseRequisitionRequestValidator : AbstractValidator<CreatePurchaseRequisitionRequest>
{
    public CreatePurchaseRequisitionRequestValidator()
    {
        RuleFor(x => x.LegalEntity).MaximumLength(20).When(x => x.LegalEntity is not null);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.Justification).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class UpdatePurchaseRequisitionRequestValidator : AbstractValidator<UpdatePurchaseRequisitionRequest>
{
    public UpdatePurchaseRequisitionRequestValidator()
    {
        RuleFor(x => x.LegalEntity).MaximumLength(20);
        RuleFor(x => x.Currency).MaximumLength(3);
        RuleFor(x => x.Justification).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CreatePurchaseRequisitionLineRequestValidator : AbstractValidator<CreatePurchaseRequisitionLineRequest>
{
    public CreatePurchaseRequisitionLineRequestValidator()
    {
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(20);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LegalEntity).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Vendor).MaximumLength(20).When(x => x.Vendor is not null);
        RuleFor(x => x.DeliveryAddress).MaximumLength(200);
    }
}

public sealed class UpdatePurchaseRequisitionLineRequestValidator : AbstractValidator<UpdatePurchaseRequisitionLineRequest>
{
    public UpdatePurchaseRequisitionLineRequestValidator()
    {
        RuleFor(x => x.Category).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Quantity).GreaterThan(0).When(x => x.Quantity.HasValue);
        RuleFor(x => x.Unit).MaximumLength(20);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).When(x => x.UnitPrice.HasValue);
        RuleFor(x => x.LegalEntity).MaximumLength(20);
        RuleFor(x => x.Vendor).MaximumLength(20);
        RuleFor(x => x.DeliveryAddress).MaximumLength(200);
    }
}

public sealed class WorkflowActionRequestValidator : AbstractValidator<WorkflowActionRequest>
{
    public WorkflowActionRequestValidator()
    {
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}

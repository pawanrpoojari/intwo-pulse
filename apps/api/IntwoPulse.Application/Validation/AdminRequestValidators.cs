using FluentValidation;
using IntwoPulse.Application.Dtos;

namespace IntwoPulse.Application.Validation;

public sealed class AssignCustomerRequestValidator : AbstractValidator<AssignCustomerRequest>
{
    public AssignCustomerRequestValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
    }
}

public sealed class SetLegalEntitiesRequestValidator : AbstractValidator<SetLegalEntitiesRequest>
{
    public SetLegalEntitiesRequestValidator()
    {
        RuleForEach(x => x.LegalEntities)
            .NotEmpty()
            .MaximumLength(20);
        RuleFor(x => x.LegalEntities).NotNull();
    }
}

public sealed class SetFeatureFlagsRequestValidator : AbstractValidator<SetFeatureFlagsRequest>
{
    public SetFeatureFlagsRequestValidator()
    {
        RuleFor(x => x.Features).NotNull();
        RuleForEach(x => x.Features).ChildRules(feature =>
        {
            feature.RuleFor(f => f.FeatureKey).NotEmpty().MaximumLength(80);
        });
    }
}

public sealed class CreateCustomerRequestValidator : AbstractValidator<CreateCustomerRequest>
{
    public CreateCustomerRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateCustomerRequestValidator : AbstractValidator<UpdateCustomerRequest>
{
    public UpdateCustomerRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class CreateDynamicsConfigRequestValidator : AbstractValidator<CreateDynamicsConfigRequest>
{
    public CreateDynamicsConfigRequestValidator()
    {
        RuleFor(x => x.EntraTenantId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.EnvironmentUrl)
            .NotEmpty()
            .MaximumLength(400)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("EnvironmentUrl must be a valid absolute URL.");
        RuleFor(x => x.DefaultLegalEntity).MaximumLength(20).When(x => x.DefaultLegalEntity is not null);
    }
}

public sealed class UpdateDynamicsConfigRequestValidator : AbstractValidator<UpdateDynamicsConfigRequest>
{
    public UpdateDynamicsConfigRequestValidator()
    {
        RuleFor(x => x.ConfigId).NotEmpty();
        RuleFor(x => x.EntraTenantId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.EnvironmentUrl)
            .NotEmpty()
            .MaximumLength(400)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("EnvironmentUrl must be a valid absolute URL.");
        RuleFor(x => x.DefaultLegalEntity).MaximumLength(20).When(x => x.DefaultLegalEntity is not null);
    }
}

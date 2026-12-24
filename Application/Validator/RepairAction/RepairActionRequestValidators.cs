using Application.Request.RepairAction;
using FluentValidation;

namespace Application.Validator.RepairAction;

public class CreateRepairActionRequestValidator
    : AbstractValidator<CreateRepairActionRequest>
{
    public CreateRepairActionRequestValidator()
    {
        RuleFor(x => x.AssetTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetTypeId must not be empty when provided.");

        RuleFor(x => x.ActionCode)
            .MaximumLength(100);

        RuleFor(x => x.ActionName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("ActionName must not be blank.")
            .MaximumLength(255);

        RuleFor(x => x.DefaultUnit)
            .MaximumLength(50);
    }
}

public class UpdateRepairActionRequestValidator
    : AbstractValidator<UpdateRepairActionRequest>
{
    public UpdateRepairActionRequestValidator()
    {
        RuleFor(x => x.AssetTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetTypeId must not be empty when provided.");

        RuleFor(x => x.ActionCode)
            .MaximumLength(100);

        RuleFor(x => x.ActionName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("ActionName must not be blank.")
            .MaximumLength(255);

        RuleFor(x => x.DefaultUnit)
            .MaximumLength(50);
    }
}

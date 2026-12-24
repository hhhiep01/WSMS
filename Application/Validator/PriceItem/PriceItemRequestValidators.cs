using Application.Request.PriceItem;
using FluentValidation;

namespace Application.Validator.PriceItem;

public class CreatePriceItemRequestValidator
    : AbstractValidator<CreatePriceItemRequest>
{
    public CreatePriceItemRequestValidator()
    {
        AddRules();
    }

    private void AddRules()
    {
        RuleFor(x => x.RepairActionId)
            .NotEmpty();

        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999);

        RuleFor(x => x.Unit)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Unit must not be blank.")
            .MaximumLength(50);

        RuleFor(x => x.UnitPrice)
            .NotNull()
            .GreaterThanOrEqualTo(0);
    }
}

public class UpdatePriceItemRequestValidator
    : AbstractValidator<UpdatePriceItemRequest>
{
    public UpdatePriceItemRequestValidator()
    {
        RuleFor(x => x.RepairActionId)
            .NotEmpty();

        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999);

        RuleFor(x => x.Unit)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("Unit must not be blank.")
            .MaximumLength(50);

        RuleFor(x => x.UnitPrice)
            .NotNull()
            .GreaterThanOrEqualTo(0);
    }
}

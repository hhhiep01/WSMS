using Application.Request.ComponentType;
using FluentValidation;

namespace Application.Validator.ComponentType;

public class CreateComponentTypeRequestValidator : AbstractValidator<CreateComponentTypeRequest>
{
    public CreateComponentTypeRequestValidator()
    {
        RuleFor(x => x.ComponentGroup)
            .MaximumLength(100);

        RuleFor(x => x.ComponentName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("ComponentName must not be blank.")
            .MaximumLength(255);

        RuleFor(x => x.Specification)
            .MaximumLength(255);

        RuleFor(x => x.DefaultUnit)
            .MaximumLength(50);
    }
}

public class UpdateComponentTypeRequestValidator : AbstractValidator<UpdateComponentTypeRequest>
{
    public UpdateComponentTypeRequestValidator()
    {
        RuleFor(x => x.ComponentGroup)
            .MaximumLength(100);

        RuleFor(x => x.ComponentName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("ComponentName must not be blank.")
            .MaximumLength(255);

        RuleFor(x => x.Specification)
            .MaximumLength(255);

        RuleFor(x => x.DefaultUnit)
            .MaximumLength(50);
    }
}

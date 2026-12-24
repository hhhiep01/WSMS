using Application.Request.AssetType;
using FluentValidation;

namespace Application.Validator.AssetType;

public class CreateAssetTypeRequestValidator : AbstractValidator<CreateAssetTypeRequest>
{
    public CreateAssetTypeRequestValidator()
    {
        RuleFor(x => x.TypeCode)
            .MaximumLength(50);

        RuleFor(x => x.TypeName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("TypeName must not be blank.")
            .MaximumLength(255);
    }
}

public class UpdateAssetTypeRequestValidator : AbstractValidator<UpdateAssetTypeRequest>
{
    public UpdateAssetTypeRequestValidator()
    {
        RuleFor(x => x.TypeCode)
            .MaximumLength(50);

        RuleFor(x => x.TypeName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("TypeName must not be blank.")
            .MaximumLength(255);
    }
}

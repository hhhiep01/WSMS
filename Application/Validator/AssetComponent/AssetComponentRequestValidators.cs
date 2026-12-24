using Application.Request.AssetComponent;
using FluentValidation;

namespace Application.Validator.AssetComponent;

public class CreateAssetComponentRequestValidator :
    AbstractValidator<CreateAssetComponentRequest>
{
    public CreateAssetComponentRequestValidator()
    {
        RuleFor(x => x.AssetId)
            .NotEmpty();

        RuleFor(x => x.ComponentTypeId)
            .NotEmpty();

        RuleFor(x => x.Quantity)
            .GreaterThan(0);
    }
}

public class UpdateAssetComponentRequestValidator :
    AbstractValidator<UpdateAssetComponentRequest>
{
    public UpdateAssetComponentRequestValidator()
    {
        RuleFor(x => x.AssetId)
            .NotEmpty();

        RuleFor(x => x.ComponentTypeId)
            .NotEmpty();

        RuleFor(x => x.Quantity)
            .GreaterThan(0);
    }
}

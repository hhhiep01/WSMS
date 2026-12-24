using Application.Request.Asset;
using FluentValidation;

namespace Application.Validator.Asset;

public class CreateAssetRequestValidator : AbstractValidator<CreateAssetRequest>
{
    public CreateAssetRequestValidator()
    {
        AddCommonRules();
    }

    private void AddCommonRules()
    {
        RuleFor(x => x.RouteId)
            .NotEmpty();

        RuleFor(x => x.AssetTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetTypeId must not be empty when provided.");

        RuleFor(x => x.SourceCode)
            .MaximumLength(150);

        RuleFor(x => x.AssetName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("AssetName must not be blank.");

        RuleFor(x => x.ManagementSymbol)
            .MaximumLength(100);

        RuleFor(x => x.QcvnCode)
            .MaximumLength(150);

        RuleFor(x => x.GisChainage)
            .MaximumLength(100);

        RuleFor(x => x.GisBank)
            .MaximumLength(50);

        RuleFor(x => x.PortcoastChainage)
            .MaximumLength(100);

        RuleFor(x => x.PortcoastBank)
            .MaximumLength(50);
    }
}

public class UpdateAssetRequestValidator : AbstractValidator<UpdateAssetRequest>
{
    public UpdateAssetRequestValidator()
    {
        RuleFor(x => x.RouteId)
            .NotEmpty();

        RuleFor(x => x.AssetTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetTypeId must not be empty when provided.");

        RuleFor(x => x.SourceCode)
            .MaximumLength(150);

        RuleFor(x => x.AssetName)
            .NotEmpty()
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("AssetName must not be blank.");

        RuleFor(x => x.ManagementSymbol)
            .MaximumLength(100);

        RuleFor(x => x.QcvnCode)
            .MaximumLength(150);

        RuleFor(x => x.GisChainage)
            .MaximumLength(100);

        RuleFor(x => x.GisBank)
            .MaximumLength(50);

        RuleFor(x => x.PortcoastChainage)
            .MaximumLength(100);

        RuleFor(x => x.PortcoastBank)
            .MaximumLength(50);
    }
}

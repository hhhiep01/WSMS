using Application.Request.AssetComponent;
using FluentValidation;

namespace Application.Validator.Query;

public class AssetComponentQueryRequestValidator :
    PagedQueryRequestValidator<AssetComponentQueryRequest>
{
    public AssetComponentQueryRequestValidator()
    {
        RuleFor(x => x.AssetId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetId must not be empty when provided.");

        RuleFor(x => x.ComponentTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("ComponentTypeId must not be empty when provided.");
    }
}

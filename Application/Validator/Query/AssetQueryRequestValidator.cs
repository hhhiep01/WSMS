using Application.Request.Asset;
using FluentValidation;

namespace Application.Validator.Query;

public class AssetQueryRequestValidator :
    PagedQueryRequestValidator<AssetQueryRequest>
{
    public AssetQueryRequestValidator()
    {
        RuleFor(x => x.RouteId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("RouteId must not be empty when provided.");

        RuleFor(x => x.AssetTypeId)
            .Must(id => !id.HasValue || id.Value != Guid.Empty)
            .WithMessage("AssetTypeId must not be empty when provided.");
    }
}

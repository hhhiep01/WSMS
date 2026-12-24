using Application.Request.PriceItem;
using FluentValidation;

namespace Application.Validator.Query;

public class PriceItemQueryRequestValidator
    : PagedQueryRequestValidator<PriceItemQueryRequest>
{
    public PriceItemQueryRequestValidator()
    {
        ValidateOptionalId(x => x.RepairActionId);

        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9999)
            .When(x => x.Year.HasValue);
    }
}

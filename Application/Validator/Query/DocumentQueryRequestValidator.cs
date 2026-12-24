using Application.Request.Document;
using FluentValidation;
namespace Application.Validator.Query;
public class DocumentQueryRequestValidator : PagedQueryRequestValidator<DocumentQueryRequest>
{
    public DocumentQueryRequestValidator()
    {
        RuleFor(x => x.DateTo).Must((x, to) => !to.HasValue || !x.DateFrom.HasValue || to >= x.DateFrom)
            .WithMessage("DateTo must be on or after DateFrom");
    }
}

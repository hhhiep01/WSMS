using Application.Request.Common;
using FluentValidation;

namespace Application.Validator.Query
{
    public abstract class PagedQueryRequestValidator<TRequest> : AbstractValidator<TRequest>
        where TRequest : PagedQueryRequest
    {
        protected PagedQueryRequestValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThanOrEqualTo(1);

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100);

            RuleFor(x => x.Search)
                .MaximumLength(200)
                .When(x => !string.IsNullOrWhiteSpace(x.Search));
        }

        protected void ValidateOptionalId(System.Linq.Expressions.Expression<Func<TRequest, Guid?>> selector)
        {
            RuleFor(selector)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("{PropertyName} must be a valid identifier.");
        }
    }
}

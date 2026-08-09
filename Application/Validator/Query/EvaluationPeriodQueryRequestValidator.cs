using Application.Request.EvaluationPeriod;
using FluentValidation;

namespace Application.Validator.Query
{
    public class EvaluationPeriodQueryRequestValidator
        : PagedQueryRequestValidator<EvaluationPeriodQueryRequest>
    {
        public EvaluationPeriodQueryRequestValidator()
        {
            ValidateOptionalId(x => x.OrganizationId);

            RuleFor(x => x.PeriodType)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("PeriodType is invalid.");

            RuleFor(x => x.Status)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("Status is invalid.");

            RuleFor(x => x)
                .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate <= x.ToDate)
                .WithMessage("FromDate must be less than or equal to ToDate.");
        }
    }
}

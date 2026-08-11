using Application.Request.PeriodResult;
using FluentValidation;

namespace Application.Validator.Query
{
    public class PeriodEvaluationSummaryQueryRequestValidator
        : PagedQueryRequestValidator<PeriodEvaluationSummaryQueryRequest>
    {
        public PeriodEvaluationSummaryQueryRequestValidator()
        {
            RuleFor(x => x.Status)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("Status is invalid.");

            RuleFor(x => x.Rating)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("Rating is invalid.");
        }
    }
}

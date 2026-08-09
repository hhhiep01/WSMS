using Application.Request.TaskEvaluation;
using FluentValidation;

namespace Application.Validator.TaskEvaluation
{
    public class EvaluateTaskRequestValidator : AbstractValidator<EvaluateTaskRequest>
    {
        public EvaluateTaskRequestValidator()
        {
            RuleFor(x => x.ProgressPercent)
                .InclusiveBetween(0, 100)
                .WithMessage("Progress percent must be between 0 and 100.");

            RuleFor(x => x.QualityPercent)
                .InclusiveBetween(0, 100)
                .WithMessage("Quality percent must be between 0 and 100.");

            RuleFor(x => x.Decision)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Decision is required.")
                .Must(value => value.HasValue && Enum.IsDefined(value.Value))
                .WithMessage("Decision is invalid.");
        }
    }
}

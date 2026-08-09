using Application.Request.Task;
using FluentValidation;

namespace Application.Validator.Task
{
    public class UpdateTaskResultRequestValidator : AbstractValidator<UpdateTaskResultRequest>
    {
        public UpdateTaskResultRequestValidator()
        {
            RuleFor(x => x.ProgressPercent)
                .InclusiveBetween(0, 100)
                .WithMessage("Progress percent must be between 0 and 100.");
        }
    }
}

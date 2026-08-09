using Application.Request.Task;
using Domain.Enums;
using FluentValidation;

namespace Application.Validator.Task
{
    public class UpdateTaskRequestValidator : AbstractValidator<UpdateTaskRequest>
    {
        public UpdateTaskRequestValidator()
        {
            RuleFor(x => x.PeriodId)
                .NotEmpty()
                .WithMessage("Period is required.");

            RuleFor(x => x.WorkTemplateId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("Work template is invalid.");

            RuleFor(x => x.AssigneeId)
                .NotEmpty()
                .WithMessage("Assignee is required.");

            RuleFor(x => x.Title)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Task title is required.")
                .MaximumLength(500)
                .WithMessage("Task title must be 500 characters or less.");

            RuleFor(x => x.WorkType)
                .Must(Enum.IsDefined)
                .WithMessage("Work type is invalid.");

            RuleFor(x => x.AssignedDate)
                .NotEmpty()
                .WithMessage("Assigned date is required.");

            RuleFor(x => x.DueDate)
                .NotEmpty()
                .WithMessage("Due date is required.");

            RuleFor(x => x)
                .Must(x => x.AssignedDate <= x.DueDate)
                .WithMessage("Due date must be greater than or equal to assigned date.");

            RuleFor(x => x)
                .Must(x => !x.CompletedDate.HasValue || x.CompletedDate.Value >= x.AssignedDate)
                .WithMessage("Completed date must be greater than or equal to assigned date.");

            RuleFor(x => x.BaseScore)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Base score must be greater than or equal to 0.");

            RuleFor(x => x.DifficultyPercent)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Difficulty percent must be greater than or equal to 0.");

            RuleFor(x => x.ProgressPercent)
                .InclusiveBetween(0, 100)
                .WithMessage("Progress percent must be between 0 and 100.");

            RuleFor(x => x.Status)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Task status is required.")
                .Must(BeValidStatus)
                .WithMessage("Task status is invalid.");
        }

        private static bool BeValidStatus(string status)
        {
            return Enum.TryParse<WorkTaskStatus>(status.Trim(), true, out var parsed)
                && Enum.IsDefined(parsed);
        }
    }
}

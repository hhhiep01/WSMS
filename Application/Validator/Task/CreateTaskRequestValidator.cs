using Application.Request.Task;
using FluentValidation;

namespace Application.Validator.Task
{
    public class CreateTaskRequestValidator : AbstractValidator<CreateTaskRequest>
    {
        public CreateTaskRequestValidator()
        {
            RuleFor(x => x.PeriodId)
                .NotEmpty()
                .WithMessage("Period is required.");

            RuleFor(x => x.WorkTemplateId)
                .NotEmpty()
                .WithMessage("Work template is required.");

            RuleFor(x => x.AssigneeId)
                .NotEmpty()
                .WithMessage("Assignee is required.");

            RuleFor(x => x.Title)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Task title is required.")
                .MaximumLength(500)
                .WithMessage("Task title must be 500 characters or less.");

            RuleFor(x => x.AssignedDate)
                .NotEmpty()
                .WithMessage("Assigned date is required.");

            RuleFor(x => x.DueDate)
                .NotEmpty()
                .WithMessage("Due date is required.");

            RuleFor(x => x)
                .Must(x => x.AssignedDate <= x.DueDate)
                .WithMessage("Assigned date must be less than or equal to due date.");
        }
    }
}

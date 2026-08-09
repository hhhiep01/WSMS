using Application.Request.Task;
using FluentValidation;

namespace Application.Validator.Query
{
    public class TaskQueryRequestValidator : PagedQueryRequestValidator<TaskQueryRequest>
    {
        public TaskQueryRequestValidator()
        {
            ValidateOptionalId(x => x.PeriodId);
            ValidateOptionalId(x => x.WorkTemplateId);
            ValidateOptionalId(x => x.OrganizationId);
            ValidateOptionalId(x => x.AssignedBy);
            ValidateOptionalId(x => x.AssigneeId);

            RuleFor(x => x.WorkType)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("WorkType is invalid.");

            RuleFor(x => x.Status)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("Status is invalid.");

            RuleFor(x => x)
                .Must(x => !x.DueDateFrom.HasValue
                    || !x.DueDateTo.HasValue
                    || x.DueDateFrom <= x.DueDateTo)
                .WithMessage("DueDateFrom must be less than or equal to DueDateTo.");
        }
    }
}

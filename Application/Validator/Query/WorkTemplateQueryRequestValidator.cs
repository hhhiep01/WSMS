using Application.Request.WorkTemplate;
using FluentValidation;

namespace Application.Validator.Query
{
    public class WorkTemplateQueryRequestValidator : PagedQueryRequestValidator<WorkTemplateQueryRequest>
    {
        public WorkTemplateQueryRequestValidator()
        {
            ValidateOptionalId(x => x.WorkCategoryId);
            ValidateOptionalId(x => x.OrganizationId);

            RuleFor(x => x.WorkType)
                .Must(value => !value.HasValue || Enum.IsDefined(value.Value))
                .WithMessage("WorkType is invalid.");
        }
    }
}

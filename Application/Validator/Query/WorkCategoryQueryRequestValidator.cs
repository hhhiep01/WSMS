using Application.Request.WorkCategory;

namespace Application.Validator.Query
{
    public class WorkCategoryQueryRequestValidator : PagedQueryRequestValidator<WorkCategoryQueryRequest>
    {
        public WorkCategoryQueryRequestValidator()
        {
            ValidateOptionalId(x => x.OrganizationId);
        }
    }
}

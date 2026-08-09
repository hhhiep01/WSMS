using Application.Request.Common;

namespace Application.Request.WorkCategory
{
    public class WorkCategoryQueryRequest : PagedQueryRequest
    {
        public Guid? OrganizationId { get; set; }
        public bool? IsActive { get; set; }
    }
}

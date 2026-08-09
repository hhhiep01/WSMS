using Application.Request.Common;
using Domain.Enums;

namespace Application.Request.WorkTemplate
{
    public class WorkTemplateQueryRequest : PagedQueryRequest
    {
        public Guid? WorkCategoryId { get; set; }
        public Guid? OrganizationId { get; set; }
        public WorkType? WorkType { get; set; }
        public bool? IsActive { get; set; }
    }
}

using Application.Request.Common;
using Domain.Enums;

namespace Application.Request.CommonCriterion
{
    public class CommonCriterionQueryRequest : PagedQueryRequest
    {
        public Guid? OrganizationId { get; set; }
        public Guid? ParentId { get; set; }
        public CriterionType? CriterionType { get; set; }
        public bool? IsActive { get; set; }
    }
}

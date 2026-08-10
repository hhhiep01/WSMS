using Domain.Enums;

namespace Application.Request.CommonCriterion
{
    public class UpdateCommonCriterionRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid? ParentId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        public CriterionType CriterionType { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

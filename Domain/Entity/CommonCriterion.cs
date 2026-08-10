using Domain.Enums;

namespace Domain.Entity
{
    public class CommonCriterion : Base
    {
        public Guid Id { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid? ParentId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        public CriterionType CriterionType { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;

        public Organization Organization { get; set; } = null!;
        public CommonCriterion? Parent { get; set; }
        public List<CommonCriterion> Children { get; set; } = [];
        public List<EmployeeCriterionScore> EmployeeCriterionScores { get; set; } = [];
    }
}

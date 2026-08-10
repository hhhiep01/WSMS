using Domain.Enums;

namespace Application.Response.CommonCriterion
{
    public class CommonCriterionResponse
    {
        public Guid Id { get; set; }
        public Guid OrganizationId { get; set; }
        public string? OrganizationName { get; set; }
        public Guid? ParentId { get; set; }
        public string? ParentCode { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        public CriterionType CriterionType { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}

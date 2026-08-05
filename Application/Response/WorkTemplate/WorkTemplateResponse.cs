using Application.Response.WorkCategory;
using Domain.Enums;

namespace Application.Response.WorkTemplate
{
    public class WorkTemplateResponse
    {
        public Guid Id { get; set; }
        public WorkCategoryResponse? WorkCategory { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ExpectedOutput { get; set; }
        public string? StandardDeadline { get; set; }
        public WorkType WorkType { get; set; }
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; }
        public string? EvidenceRequirement { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}

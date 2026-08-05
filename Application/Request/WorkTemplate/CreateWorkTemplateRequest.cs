using Domain.Enums;

namespace Application.Request.WorkTemplate
{
    public class CreateWorkTemplateRequest
    {
        public Guid WorkCategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ExpectedOutput { get; set; }
        public string? StandardDeadline { get; set; }
        public WorkType WorkType { get; set; }
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; } = 100;
        public string? EvidenceRequirement { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

namespace Domain.Entity
{
    public class WorkTemplate : Base
    {
        public Guid Id { get; set; }
        public Guid WorkCategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ExpectedOutput { get; set; }
        public string? StandardDeadline { get; set; }
        public string WorkType { get; set; } = string.Empty;
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; } = 100;
        public string? EvidenceRequirement { get; set; }
        public bool IsActive { get; set; } = true;
        public WorkCategory WorkCategory { get; set; } = null!;
        public List<WorkTask> Tasks { get; set; } = [];
    }
}

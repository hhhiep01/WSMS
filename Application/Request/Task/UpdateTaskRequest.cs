using Domain.Enums;

namespace Application.Request.Task
{
    public class UpdateTaskRequest
    {
        public Guid PeriodId { get; set; }
        public Guid? WorkTemplateId { get; set; }
        public Guid AssignedBy { get; set; }
        public Guid AssigneeId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ExpectedOutput { get; set; }
        public WorkType WorkType { get; set; }
        public DateOnly AssignedDate { get; set; }
        public DateOnly DueDate { get; set; }
        public DateOnly? CompletedDate { get; set; }
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; } = 100;
        public decimal ProgressPercent { get; set; }
        public string? ResultDescription { get; set; }
        public string Status { get; set; } = "NEW";
    }
}

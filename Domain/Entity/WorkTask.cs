using Domain.Enums;

namespace Domain.Entity
{
    public class WorkTask : Base
    {
        public Guid Id { get; set; }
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
        public WorkTaskStatus Status { get; set; } = WorkTaskStatus.NEW;

        public EvaluationPeriod Period { get; set; } = null!;
        public WorkTemplate? WorkTemplate { get; set; }
        public UserAccount Assigner { get; set; } = null!;
        public UserAccount Assignee { get; set; } = null!;
        public List<TaskEvidence> Evidences { get; set; } = [];
        public List<TaskEvaluation> Evaluations { get; set; } = [];
    }
}

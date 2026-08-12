using Domain.Enums;

namespace Application.Response.Dashboard
{
    public class PersonalDashboardOverviewResponse
    {
        public Guid? PeriodId { get; set; }
        public string? PeriodName { get; set; }
        public int TotalTasks { get; set; }
        public int NewTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int WaitingEvaluationTasks { get; set; }
        public int RevisionRequiredTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int CancelledTasks { get; set; }
        public int OverdueTasks { get; set; }
        public int DueSoonTasks { get; set; }
    }

    public class PersonalAttentionTaskResponse
    {
        public Guid TaskId { get; set; }
        public string Title { get; set; } = string.Empty;
        public Guid PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public WorkTaskStatus Status { get; set; }
        public decimal ProgressPercent { get; set; }
        public DateOnly DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public bool IsDueSoon { get; set; }
    }
}

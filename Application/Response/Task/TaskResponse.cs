using Application.Response.EvaluationPeriod;
using Application.Response.UserAccount;
using Application.Response.WorkTemplate;

namespace Application.Response.Task
{
    public class TaskResponse
    {
        public Guid Id { get; set; }
        public EvaluationPeriodResponse? Period { get; set; }
        public WorkTemplateResponse? WorkTemplate { get; set; }
        public UserAccountResponse? Assigner { get; set; }
        public UserAccountResponse? Assignee { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ExpectedOutput { get; set; }
        public string WorkType { get; set; } = string.Empty;
        public DateOnly AssignedDate { get; set; }
        public DateOnly DueDate { get; set; }
        public DateOnly? CompletedDate { get; set; }
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; }
        public decimal ProgressPercent { get; set; }
        public string? ResultDescription { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}

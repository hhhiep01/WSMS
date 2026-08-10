using Domain.Enums;

namespace Application.Response.PeriodResult
{
    public class PeriodResultResponse
    {
        public Guid PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public decimal CommonScore { get; set; }
        public decimal CommonMaxScore { get; set; } = 30;
        public decimal TaskScore { get; set; }
        public decimal TaskMaxScore { get; set; } = 70;
        public decimal TotalScore { get; set; }
        public decimal TotalMaxScore { get; set; } = 100;
        public PerformanceRating? SelfProposedRating { get; set; }
        public EmployeeEvaluationStatus Status { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}

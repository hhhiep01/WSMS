using Domain.Enums;

namespace Application.Response.PeriodResult
{
    public class PeriodEvaluationSummaryResponse
    {
        public Guid PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public PeriodStatus PeriodStatus { get; set; }
        public int TotalEmployees { get; set; }
        public List<PeriodEvaluationSummaryItemResponse> Results { get; set; } = [];
    }

    public class PeriodEvaluationSummaryItemResponse
    {
        public Guid UserId { get; set; }
        public string? FullName { get; set; }
        public decimal CommonScore { get; set; }
        public decimal CommonMaxScore { get; set; } = 30;
        public decimal TaskScore { get; set; }
        public decimal TaskMaxScore { get; set; } = 70;
        public decimal TotalScore { get; set; }
        public decimal TotalMaxScore { get; set; } = 100;
        public PerformanceRating? SelfProposedRating { get; set; }
        public decimal? ManagerScore { get; set; }
        public PerformanceRating? ManagerProposedRating { get; set; }
        public string? KeyTaskAssessment { get; set; }
        public EmployeeEvaluationStatus Status { get; set; }
    }
}

using Domain.Enums;

namespace Application.Response.PeriodReview
{
    public class PeriodReviewDetailResponse
    {
        public Guid PeriodId { get; set; }
        public string PeriodName { get; set; } = string.Empty;
        public PeriodReviewEmployeeInfoResponse Employee { get; set; } = new();
        public decimal CommonScore { get; set; }
        public decimal CommonMaxScore { get; set; } = 30;
        public decimal TaskScore { get; set; }
        public decimal TaskMaxScore { get; set; } = 70;
        public decimal TotalScore { get; set; }
        public decimal TotalMaxScore { get; set; } = 100;
        public PerformanceRating? SelfProposedRating { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public EmployeeEvaluationStatus Status { get; set; }
        public decimal? ManagerScore { get; set; }
        public PerformanceRating? ManagerProposedRating { get; set; }
        public string? KeyTaskAssessment { get; set; }
        public Guid? ReviewedBy { get; set; }
        public string? ReviewerName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public List<PeriodReviewCriterionResponse> Criteria { get; set; } = [];
        public List<PeriodReviewTaskResponse> Tasks { get; set; } = [];
    }

    public class PeriodReviewEmployeeInfoResponse
    {
        public Guid Id { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
    }

    public class PeriodReviewCriterionResponse
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public CriterionType CriterionType { get; set; }
        public decimal MaxScore { get; set; }
        public int SortOrder { get; set; }
        public bool? IsMet { get; set; }
        public decimal? SelfScore { get; set; }
        public string? SelfNote { get; set; }
        public List<PeriodReviewCriterionResponse> Children { get; set; } = [];
    }

    public class PeriodReviewTaskResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public WorkType WorkType { get; set; }
        public DateOnly AssignedDate { get; set; }
        public DateOnly DueDate { get; set; }
        public DateOnly? CompletedDate { get; set; }
        public decimal BaseScore { get; set; }
        public decimal DifficultyPercent { get; set; }
        public decimal MaxConvertedScore { get; set; }
        public decimal ProgressPercent { get; set; }
        public string? ResultDescription { get; set; }
        public WorkTaskStatus Status { get; set; }
        public PeriodReviewTaskEvaluationResponse? FinalEvaluation { get; set; }
    }

    public class PeriodReviewTaskEvaluationResponse
    {
        public Guid Id { get; set; }
        public Guid EvaluatorId { get; set; }
        public string? EvaluatorName { get; set; }
        public int EvaluationRound { get; set; }
        public decimal ProgressPercent { get; set; }
        public decimal QualityPercent { get; set; }
        public decimal ActualScore { get; set; }
        public decimal ConvertedScore { get; set; }
        public EvaluationDecision Decision { get; set; }
        public string? Comment { get; set; }
        public DateTime EvaluatedAt { get; set; }
    }
}

using Domain.Enums;

namespace Domain.Entity
{
    public class EmployeePeriodResult : Base
    {
        public Guid Id { get; set; }
        public Guid PeriodId { get; set; }
        public Guid UserId { get; set; }
        public decimal CommonScore { get; set; }
        public decimal TaskScore { get; set; }
        public decimal TotalScore { get; set; }
        public PerformanceRating? SelfProposedRating { get; set; }
        public decimal? ManagerScore { get; set; }
        public PerformanceRating? ManagerProposedRating { get; set; }
        public string? KeyTaskAssessment { get; set; }
        public Guid? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public EmployeeEvaluationStatus Status { get; set; } = EmployeeEvaluationStatus.DRAFT;
        public DateTime? SubmittedAt { get; set; }

        public EvaluationPeriod Period { get; set; } = null!;
        public UserAccount User { get; set; } = null!;
        public UserAccount? Reviewer { get; set; }
    }
}

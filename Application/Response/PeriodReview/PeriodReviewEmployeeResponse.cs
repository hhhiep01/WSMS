using Domain.Enums;

namespace Application.Response.PeriodReview
{
    public class PeriodReviewEmployeeResponse
    {
        public Guid UserId { get; set; }
        public string? FullName { get; set; }
        public decimal CommonScore { get; set; }
        public decimal TaskScore { get; set; }
        public decimal TotalScore { get; set; }
        public PerformanceRating? SelfProposedRating { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public EmployeeEvaluationStatus Status { get; set; }
    }
}

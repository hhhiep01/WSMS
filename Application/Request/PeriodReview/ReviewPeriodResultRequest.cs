using Domain.Enums;

namespace Application.Request.PeriodReview
{
    public class ReviewPeriodResultRequest
    {
        public decimal? ManagerScore { get; set; }
        public PerformanceRating? ManagerProposedRating { get; set; }
        public string? KeyTaskAssessment { get; set; }
    }
}

using Domain.Enums;

namespace Application.Request.PeriodResult
{
    public class UpdateSelfProposalRequest
    {
        public PerformanceRating? SelfProposedRating { get; set; }
    }
}

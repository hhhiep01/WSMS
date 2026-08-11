using Application.Request.Common;
using Domain.Enums;

namespace Application.Request.PeriodResult
{
    public class PeriodEvaluationSummaryQueryRequest : PagedQueryRequest
    {
        public EmployeeEvaluationStatus? Status { get; set; }
        public PerformanceRating? Rating { get; set; }
    }
}

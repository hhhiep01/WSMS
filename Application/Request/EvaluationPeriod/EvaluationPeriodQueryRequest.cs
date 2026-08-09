using Application.Request.Common;
using Domain.Enums;

namespace Application.Request.EvaluationPeriod
{
    public class EvaluationPeriodQueryRequest : PagedQueryRequest
    {
        public Guid? OrganizationId { get; set; }
        public PeriodType? PeriodType { get; set; }
        public PeriodStatus? Status { get; set; }
        public DateOnly? FromDate { get; set; }
        public DateOnly? ToDate { get; set; }
    }
}

using Domain.Enums;

namespace Application.Request.EvaluationPeriod
{
    public class CreateEvaluationPeriodRequest
    {
        public Guid OrganizationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public PeriodType? PeriodType { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public PeriodStatus? Status { get; set; } = PeriodStatus.DRAFT;
    }
}

using Application.Response.Organization;
using Domain.Enums;

namespace Application.Response.EvaluationPeriod
{
    public class EvaluationPeriodResponse
    {
        public Guid Id { get; set; }
        public OrganizationResponse? Organization { get; set; }
        public string Name { get; set; } = string.Empty;
        public PeriodType PeriodType { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public PeriodStatus Status { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
    }
}

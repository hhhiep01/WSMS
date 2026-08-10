using Domain.Enums;

namespace Domain.Entity
{
    public class EvaluationPeriod : Base
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public PeriodType PeriodType { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public PeriodStatus Status { get; set; } = PeriodStatus.DRAFT;
        public Organization Organization { get; set; } = null!;

        // Navigation Properties
        public Guid OrganizationId { get; set; }
        public List<WorkTask> Tasks { get; set; } = [];
        public List<EmployeeCriterionScore> EmployeeCriterionScores { get; set; } = [];
        public List<EmployeePeriodResult> EmployeePeriodResults { get; set; } = [];
    }
}

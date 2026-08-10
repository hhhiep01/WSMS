namespace Domain.Entity
{
    public class EmployeeCriterionScore : Base
    {
        public Guid Id { get; set; }
        public Guid PeriodId { get; set; }
        public Guid UserId { get; set; }
        public Guid CriterionId { get; set; }
        public bool IsMet { get; set; }
        public decimal SelfScore { get; set; }
        public string? SelfNote { get; set; }

        public EvaluationPeriod Period { get; set; } = null!;
        public UserAccount User { get; set; } = null!;
        public CommonCriterion Criterion { get; set; } = null!;
    }
}

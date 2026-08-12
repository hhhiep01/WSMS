namespace Domain.Entity
{
    public class Organization : Base
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid? ParentId { get; set; }
        public Organization? Parent { get; set; }
        public List<Organization> Children { get; set; } = [];
        public List<UserAccount> UserAccounts { get; set; } = [];
        public List<EvaluationPeriod> EvaluationPeriods { get; set; } = [];
        public List<WorkCategory> WorkCategories { get; set; } = [];
        public List<CommonCriterion> CommonCriteria { get; set; } = [];
    }
}

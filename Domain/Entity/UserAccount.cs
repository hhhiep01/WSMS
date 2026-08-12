namespace Domain.Entity
{
    public class UserAccount : Base
    {
        public Guid Id { get; set; }
        public byte[] PasswordHash { get; set; } = [];
        public byte[] PasswordSalt { get; set; } = [];
        public bool MustChangePassword { get; set; }
        public DateTime? PasswordChangedAt { get; set; }
        public int TokenVersion { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public Guid? RoleId { get; set; }
        public Guid? OrganizationId { get; set; }
        public Role? Role { get; set; }
        public Organization? Organization { get; set; }
        public List<EmailVerification> EmailVerifications { get; set; } = [];
        public List<WorkTask> AssignedTasks { get; set; } = [];
        public List<WorkTask> ReceivedTasks { get; set; } = [];
        public List<TaskEvidence> UploadedEvidences { get; set; } = [];
        public List<TaskEvaluation> PerformedEvaluations { get; set; } = [];
        public List<EmployeeCriterionScore> CriterionScores { get; set; } = [];
        public List<EmployeePeriodResult> PeriodResults { get; set; } = [];
        public List<EmployeePeriodResult> ReviewedPeriodResults { get; set; } = [];
    }
}

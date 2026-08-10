using Domain.Entity;
using Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<UserAccount> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<EvaluationPeriod> EvaluationPeriods { get; set; }
        public DbSet<WorkCategory> WorkCategories { get; set; }
        public DbSet<WorkTemplate> WorkTemplates { get; set; }
        public DbSet<WorkTask> Tasks { get; set; }
        public DbSet<TaskEvidence> TaskEvidences { get; set; }
        public DbSet<TaskEvaluation> TaskEvaluations { get; set; }
        public DbSet<CommonCriterion> CommonCriteria { get; set; }
        public DbSet<EmployeeCriterionScore> EmployeeCriterionScores { get; set; }
        public DbSet<EmployeePeriodResult> EmployeePeriodResults { get; set; }
        public DbSet<EmailVerification> EmailVerifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfiguration(new UserAccountConfig());
            modelBuilder.ApplyConfiguration(new RoleConfig());
            modelBuilder.ApplyConfiguration(new OrganizationConfig());
            modelBuilder.ApplyConfiguration(new EvaluationPeriodConfig());
            modelBuilder.ApplyConfiguration(new WorkCategoryConfig());
            modelBuilder.ApplyConfiguration(new WorkTemplateConfig());
            modelBuilder.ApplyConfiguration(new WorkTaskConfig());
            modelBuilder.ApplyConfiguration(new TaskEvidenceConfig());
            modelBuilder.ApplyConfiguration(new TaskEvaluationConfig());
            modelBuilder.ApplyConfiguration(new CommonCriterionConfig());
            modelBuilder.ApplyConfiguration(new EmployeeCriterionScoreConfig());
            modelBuilder.ApplyConfiguration(new EmployeePeriodResultConfig());
            modelBuilder.ApplyConfiguration(new EmailVerificationConfig());
        }
    }
}

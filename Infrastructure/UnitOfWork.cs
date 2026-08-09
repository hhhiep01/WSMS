using Application;
using Application.Repository;
using Infrastructure.Repositories;

namespace Infrastructure
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;
        public IUserAccountRepository UserAccounts { get; }
        public IRoleRepository Roles { get; }
        public IOrganizationRepository Organizations { get; }
        public IEvaluationPeriodRepository EvaluationPeriods { get; }
        public IWorkCategoryRepository WorkCategories { get; }
        public IWorkTemplateRepository WorkTemplates { get; }
        public IWorkTaskRepository WorkTasks { get; }
        public ITaskEvidenceRepository TaskEvidences { get; }
        public ITaskEvaluationRepository TaskEvaluations { get; }
        public IEmailVerificationRepository EmailVerifications { get; }

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
            UserAccounts = new UserAccountRepository(context);
            Roles = new RoleRepository(context);
            Organizations = new OrganizationRepository(context);
            EvaluationPeriods = new EvaluationPeriodRepository(context);
            WorkCategories = new WorkCategoryRepository(context);
            WorkTemplates = new WorkTemplateRepository(context);
            WorkTasks = new WorkTaskRepository(context);
            TaskEvidences = new TaskEvidenceRepository(context);
            TaskEvaluations = new TaskEvaluationRepository(context);
            EmailVerifications = new EmailVerificationRepository(context);
        }

        public async Task SaveChangeAsync()
        {
            await _context.SaveChangesAsync();
        }

        public Task<T> ExecuteScalarAsync<T>(string sql)
        {
            throw new NotImplementedException();
        }

        public Task ExecuteRawSqlAsync(string sql)
        {
            throw new NotImplementedException();
        }
    }
}

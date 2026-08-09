using Application.Repository;

namespace Application
{
    public interface IUnitOfWork
    {
        IUserAccountRepository UserAccounts { get; }
        IRoleRepository Roles { get; }
        IOrganizationRepository Organizations { get; }
        IEvaluationPeriodRepository EvaluationPeriods { get; }
        IWorkCategoryRepository WorkCategories { get; }
        IWorkTemplateRepository WorkTemplates { get; }
        IWorkTaskRepository WorkTasks { get; }
        ITaskEvidenceRepository TaskEvidences { get; }
        ITaskEvaluationRepository TaskEvaluations { get; }
        IEmailVerificationRepository EmailVerifications { get; }

        Task SaveChangeAsync();
        Task<T> ExecuteScalarAsync<T>(string sql);
        Task ExecuteRawSqlAsync(string sql);
    }
}

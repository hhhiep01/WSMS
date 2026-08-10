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
        ICommonCriterionRepository CommonCriteria { get; }
        IEmployeeCriterionScoreRepository EmployeeCriterionScores { get; }
        IEmployeePeriodResultRepository EmployeePeriodResults { get; }
        IEmailVerificationRepository EmailVerifications { get; }

        Task SaveChangeAsync();
        Task ExecuteInTransactionAsync(Func<Task> action);
        Task<T> ExecuteScalarAsync<T>(string sql);
        Task ExecuteRawSqlAsync(string sql);
    }
}

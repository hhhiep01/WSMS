using Application.Repository;

namespace Application
{
    public interface IUnitOfWork
    {
        IUserAccountRepository UserAccounts { get; }
        IRoleRepository Roles { get; }
        IEmailVerificationRepository EmailVerifications { get; }

        Task SaveChangeAsync();
        Task<T> ExecuteScalarAsync<T>(string sql);
        Task ExecuteRawSqlAsync(string sql);
    }
}

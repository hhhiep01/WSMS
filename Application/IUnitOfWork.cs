using Application.Repository;

namespace Application
{
    public interface IUnitOfWork
    {
        IUserAccountRepository UserAccounts { get; }
        IRoleRepository Roles { get; }
        IRouteRepository Routes { get; }

        Task SaveChangeAsync();
        Task ExecuteInTransactionAsync(Func<Task> action);
    }
}

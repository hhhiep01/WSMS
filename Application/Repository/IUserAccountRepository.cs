using Application.Request.UserAccount;
using Domain.Entity;

namespace Application.Repository
{
    public interface IUserAccountRepository : IGenericRepository<UserAccount>
    {
        Task<(List<UserAccount> Items, int TotalCount)> GetPagedAsync(UserAccountQueryRequest request);
    }
}

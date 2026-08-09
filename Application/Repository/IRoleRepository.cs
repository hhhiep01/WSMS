using Application.Request.Role;
using Domain.Entity;

namespace Application.Repository
{
    public interface IRoleRepository : IGenericRepository<Role>
    {
        Task<(List<Role> Items, int TotalCount)> GetPagedAsync(RoleQueryRequest request);
    }
}

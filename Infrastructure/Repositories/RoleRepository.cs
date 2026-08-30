using Application.Repository;
using Application.Request.Role;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class RoleRepository : GenericRepository<Role>, IRoleRepository
    {
        public RoleRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<Role> Items, int TotalCount)> GetPagedAsync(RoleQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => !x.IsDeleted
                    && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                    && (string.IsNullOrEmpty(search)
                        || x.Code.ToLower().Contains(search)
                        || x.Name.ToLower().Contains(search)))
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

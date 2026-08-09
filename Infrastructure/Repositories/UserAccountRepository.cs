using Application.Repository;
using Application.Request.UserAccount;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class UserAccountRepository : GenericRepository<UserAccount>, IUserAccountRepository
    {
        public UserAccountRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<UserAccount> Items, int TotalCount)> GetPagedAsync(UserAccountQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => (!request.RoleId.HasValue || x.RoleId == request.RoleId)
                    && (!request.OrganizationId.HasValue || x.OrganizationId == request.OrganizationId)
                    && (string.IsNullOrEmpty(search)
                        || (x.FullName != null && x.FullName.ToLower().Contains(search))
                        || (x.Email != null && x.Email.ToLower().Contains(search))))
                .Include(x => x.Role)
                .Include(x => x.Organization)
                .OrderBy(x => x.FullName)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

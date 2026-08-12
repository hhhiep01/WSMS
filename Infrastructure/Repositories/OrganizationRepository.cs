using Application.Repository;
using Application.Request.Organization;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class OrganizationRepository : GenericRepository<Organization>, IOrganizationRepository
    {
        public OrganizationRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<Organization> Items, int TotalCount)> GetPagedAsync(OrganizationQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Include(x => x.Parent)
                .Where(x => string.IsNullOrEmpty(search)
                    || x.Code.ToLower().Contains(search)
                    || x.Name.ToLower().Contains(search))
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }

        public Task<Organization?> GetWithParentAsync(Guid id)
        {
            return _db
                .Include(x => x.Parent)
                .FirstOrDefaultAsync(x => x.Id == id);
        }
    }
}

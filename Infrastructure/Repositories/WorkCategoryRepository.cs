using Application.Repository;
using Application.Request.WorkCategory;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class WorkCategoryRepository : GenericRepository<WorkCategory>, IWorkCategoryRepository
    {
        public WorkCategoryRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<WorkCategory> Items, int TotalCount)> GetPagedAsync(WorkCategoryQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => (!request.OrganizationId.HasValue || x.OrganizationId == request.OrganizationId)
                    && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                    && (string.IsNullOrEmpty(search)
                        || x.Code.ToLower().Contains(search)
                        || x.Name.ToLower().Contains(search)
                        || (x.Description != null && x.Description.ToLower().Contains(search))))
                .Include(x => x.Organization)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

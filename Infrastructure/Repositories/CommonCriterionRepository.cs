using Application.Repository;
using Application.Request.CommonCriterion;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class CommonCriterionRepository : GenericRepository<CommonCriterion>, ICommonCriterionRepository
    {
        public CommonCriterionRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<CommonCriterion> Items, int TotalCount)> GetPagedAsync(CommonCriterionQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => (!request.OrganizationId.HasValue || x.OrganizationId == request.OrganizationId)
                    && (!request.ParentId.HasValue || x.ParentId == request.ParentId)
                    && (!request.CriterionType.HasValue || x.CriterionType == request.CriterionType)
                    && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                    && (string.IsNullOrEmpty(search)
                        || x.Code.ToLower().Contains(search)
                        || x.Content.ToLower().Contains(search)))
                .Include(x => x.Organization)
                .Include(x => x.Parent)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

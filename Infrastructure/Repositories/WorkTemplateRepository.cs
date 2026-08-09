using Application.Repository;
using Application.Request.WorkTemplate;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class WorkTemplateRepository : GenericRepository<WorkTemplate>, IWorkTemplateRepository
    {
        public WorkTemplateRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<WorkTemplate> Items, int TotalCount)> GetPagedAsync(WorkTemplateQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => (!request.WorkCategoryId.HasValue || x.WorkCategoryId == request.WorkCategoryId)
                    && (!request.OrganizationId.HasValue || x.WorkCategory.OrganizationId == request.OrganizationId)
                    && (!request.WorkType.HasValue || x.WorkType == request.WorkType)
                    && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                    && (string.IsNullOrEmpty(search)
                        || x.Name.ToLower().Contains(search)
                        || (x.ExpectedOutput != null && x.ExpectedOutput.ToLower().Contains(search))
                        || (x.EvidenceRequirement != null && x.EvidenceRequirement.ToLower().Contains(search))))
                .Include(x => x.WorkCategory)
                    .ThenInclude(x => x.Organization)
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

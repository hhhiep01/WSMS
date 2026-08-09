using Application.Repository;
using Application.Request.EvaluationPeriod;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class EvaluationPeriodRepository : GenericRepository<EvaluationPeriod>, IEvaluationPeriodRepository
    {
        public EvaluationPeriodRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<EvaluationPeriod> Items, int TotalCount)> GetPagedAsync(
            EvaluationPeriodQueryRequest request)
        {
            var search = request.Search?.Trim().ToLower();
            var query = _db.AsNoTracking()
                .Where(x => (!request.OrganizationId.HasValue || x.OrganizationId == request.OrganizationId)
                    && (!request.PeriodType.HasValue || x.PeriodType == request.PeriodType)
                    && (!request.Status.HasValue || x.Status == request.Status)
                    && (!request.FromDate.HasValue || x.EndDate >= request.FromDate)
                    && (!request.ToDate.HasValue || x.StartDate <= request.ToDate)
                    && (string.IsNullOrEmpty(search)
                        || x.Name.ToLower().Contains(search)
                        || x.Organization.Code.ToLower().Contains(search)
                        || x.Organization.Name.ToLower().Contains(search)))
                .Include(x => x.Organization)
                .OrderByDescending(x => x.StartDate)
                .ThenBy(x => x.Name)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }
    }
}

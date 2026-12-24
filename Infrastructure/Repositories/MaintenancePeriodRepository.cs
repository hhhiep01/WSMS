using Application.Repository;
using Application.Request.MaintenancePeriod;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class MaintenancePeriodRepository
    : GenericRepository<MaintenancePeriod>, IMaintenancePeriodRepository
{
    public MaintenancePeriodRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<MaintenancePeriod> Items, int TotalCount)> GetPagedAsync(
        MaintenancePeriodQueryRequest request)
    {
        var status = string.IsNullOrWhiteSpace(request.Status)
            ? null
            : request.Status.Trim().ToUpperInvariant();
        var query = _db.AsNoTracking()
            .Include(x => x.CreatedByAccount)
            .Where(x => !x.IsDeleted
                && (!request.Year.HasValue || x.Year == request.Year)
                && (!request.Quarter.HasValue || x.Quarter == request.Quarter)
                && (status == null || x.Status == status))
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Quarter)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<MaintenancePeriod?> GetByIdWithCreatorAsync(Guid id)
    {
        return _db.AsNoTracking()
            .Include(x => x.CreatedByAccount)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public Task<bool> ExistsByYearAndQuarterAsync(
        int year,
        int quarter,
        Guid? excludedId = null)
    {
        return _db.AnyAsync(x => x.Year == year
            && x.Quarter == quarter
            && (!excludedId.HasValue || x.Id != excludedId.Value));
    }
}

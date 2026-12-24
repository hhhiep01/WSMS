using Application.Request.MaintenancePeriod;
using Domain.Entity;

namespace Application.Repository;

public interface IMaintenancePeriodRepository : IGenericRepository<MaintenancePeriod>
{
    Task<(List<MaintenancePeriod> Items, int TotalCount)> GetPagedAsync(
        MaintenancePeriodQueryRequest request);
    Task<MaintenancePeriod?> GetByIdWithCreatorAsync(Guid id);
    Task<bool> ExistsByYearAndQuarterAsync(
        int year,
        int quarter,
        Guid? excludedId = null);
}

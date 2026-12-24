using Application.Request.RepairAction;
using Domain.Entity;

namespace Application.Repository;

public interface IRepairActionRepository : IGenericRepository<RepairAction>
{
    Task<(List<RepairAction> Items, int TotalCount)> GetPagedAsync(
        RepairActionQueryRequest request);
    Task<RepairAction?> GetByIdWithAssetTypeAsync(Guid id);
    Task<bool> ExistsByActionCodeAsync(string actionCode, Guid? excludedId = null);
}

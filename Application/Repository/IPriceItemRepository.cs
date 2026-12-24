using Application.Request.PriceItem;
using Domain.Entity;

namespace Application.Repository;

public interface IPriceItemRepository : IGenericRepository<PriceItem>
{
    Task<(List<PriceItem> Items, int TotalCount)> GetPagedAsync(
        PriceItemQueryRequest request);
    Task<PriceItem?> GetByIdWithRepairActionAsync(Guid id);
    Task<bool> ExistsByRepairActionAndYearAsync(
        Guid repairActionId,
        int year,
        Guid? excludedId = null);
}

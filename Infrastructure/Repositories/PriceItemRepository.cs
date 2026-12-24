using Application.Repository;
using Application.Request.PriceItem;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class PriceItemRepository
    : GenericRepository<PriceItem>, IPriceItemRepository
{
    public PriceItemRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<PriceItem> Items, int TotalCount)> GetPagedAsync(
        PriceItemQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Include(x => x.RepairAction)
            .Where(x => !x.IsDeleted
                && (!request.RepairActionId.HasValue
                    || x.RepairActionId == request.RepairActionId)
                && (!request.Year.HasValue || x.Year == request.Year)
                && (string.IsNullOrEmpty(search)
                    || (x.RepairAction.ActionCode != null
                        && x.RepairAction.ActionCode.ToLower().Contains(search))
                    || x.RepairAction.ActionName.ToLower().Contains(search)
                    || x.Unit.ToLower().Contains(search)
                    || (x.Note != null && x.Note.ToLower().Contains(search))))
            .OrderByDescending(x => x.Year)
            .ThenBy(x => x.RepairAction.ActionName)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<PriceItem?> GetByIdWithRepairActionAsync(Guid id)
    {
        return _db.AsNoTracking()
            .Include(x => x.RepairAction)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public Task<bool> ExistsByRepairActionAndYearAsync(
        Guid repairActionId,
        int year,
        Guid? excludedId = null)
    {
        return _db.AnyAsync(x => x.RepairActionId == repairActionId
            && x.Year == year
            && (!excludedId.HasValue || x.Id != excludedId.Value));
    }
}

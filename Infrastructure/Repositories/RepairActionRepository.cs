using Application.Repository;
using Application.Request.RepairAction;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class RepairActionRepository
    : GenericRepository<RepairAction>, IRepairActionRepository
{
    public RepairActionRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<RepairAction> Items, int TotalCount)> GetPagedAsync(
        RepairActionQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Include(x => x.AssetType)
            .Where(x => !x.IsDeleted
                && (!request.AssetTypeId.HasValue
                    || x.AssetTypeId == request.AssetTypeId
                    || x.AssetTypeId == null)
                && (!request.IsActive.HasValue
                    || x.IsActive == request.IsActive)
                && (string.IsNullOrEmpty(search)
                    || (x.ActionCode != null
                        && x.ActionCode.ToLower().Contains(search))
                    || x.ActionName.ToLower().Contains(search)))
            .OrderBy(x => x.ActionName)
            .ThenBy(x => x.ActionCode)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<RepairAction?> GetByIdWithAssetTypeAsync(Guid id)
    {
        return _db.AsNoTracking()
            .Include(x => x.AssetType)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public Task<bool> ExistsByActionCodeAsync(
        string actionCode,
        Guid? excludedId = null)
    {
        return _db.AnyAsync(x => x.ActionCode == actionCode
            && (!excludedId.HasValue || x.Id != excludedId.Value));
    }
}

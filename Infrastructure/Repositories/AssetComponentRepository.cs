using Application.Repository;
using Application.Request.AssetComponent;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AssetComponentRepository :
    GenericRepository<AssetComponent>, IAssetComponentRepository
{
    public AssetComponentRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<AssetComponent> Items, int TotalCount)> GetPagedAsync(
        AssetComponentQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Include(x => x.Asset)
            .Include(x => x.ComponentType)
            .Where(x => !x.IsDeleted
                && (!request.AssetId.HasValue || x.AssetId == request.AssetId)
                && (!request.ComponentTypeId.HasValue
                    || x.ComponentTypeId == request.ComponentTypeId)
                && (string.IsNullOrEmpty(search)
                    || (x.Asset.SourceCode != null
                        && x.Asset.SourceCode.ToLower().Contains(search))
                    || x.Asset.AssetName.ToLower().Contains(search)
                    || (x.ComponentType.ComponentGroup != null
                        && x.ComponentType.ComponentGroup.ToLower().Contains(search))
                    || x.ComponentType.ComponentName.ToLower().Contains(search)
                    || (x.ComponentType.Specification != null
                        && x.ComponentType.Specification.ToLower().Contains(search))))
            .OrderBy(x => x.Asset.AssetName)
            .ThenBy(x => x.ComponentType.ComponentGroup)
            .ThenBy(x => x.ComponentType.ComponentName)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<AssetComponent?> GetByIdWithDetailsAsync(Guid id)
    {
        return _db.AsNoTracking()
            .Include(x => x.Asset)
            .Include(x => x.ComponentType)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }
}

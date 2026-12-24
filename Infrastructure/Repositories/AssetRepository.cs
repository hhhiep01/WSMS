using Application.Repository;
using Application.Request.Asset;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AssetRepository : GenericRepository<Asset>, IAssetRepository
{
    public AssetRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<Asset> Items, int TotalCount)> GetPagedAsync(
        AssetQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Include(x => x.Route)
            .Include(x => x.AssetType)
            .Where(x => !x.IsDeleted
                && (!request.RouteId.HasValue || x.RouteId == request.RouteId)
                && (!request.AssetTypeId.HasValue
                    || x.AssetTypeId == request.AssetTypeId)
                && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                && (string.IsNullOrEmpty(search)
                    || (x.SourceCode != null
                        && x.SourceCode.ToLower().Contains(search))
                    || x.AssetName.ToLower().Contains(search)
                    || (x.ManagementSymbol != null
                        && x.ManagementSymbol.ToLower().Contains(search))
                    || (x.QcvnCode != null
                        && x.QcvnCode.ToLower().Contains(search))))
            .OrderBy(x => x.AssetName)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<Asset?> GetByIdWithDetailsAsync(Guid id)
    {
        return _db.AsNoTracking()
            .Include(x => x.Route)
            .Include(x => x.AssetType)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }
}

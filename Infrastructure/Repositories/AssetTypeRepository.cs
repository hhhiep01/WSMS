using Application.Repository;
using Application.Request.AssetType;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AssetTypeRepository : GenericRepository<AssetType>, IAssetTypeRepository
{
    public AssetTypeRepository(AppDbContext context) : base(context)
    {
    }

    public Task<(List<AssetType> Items, int TotalCount)> GetPagedAsync(
        AssetTypeQueryRequest request)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking()
            .Where(x => !x.IsDeleted
                && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
                && (string.IsNullOrEmpty(search)
                    || (x.TypeCode != null && x.TypeCode.ToLower().Contains(search))
                    || x.TypeName.ToLower().Contains(search)))
            .OrderBy(x => x.TypeName)
            .ThenBy(x => x.Id);

        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }
}

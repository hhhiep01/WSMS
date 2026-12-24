using Application.Request.Asset;
using Domain.Entity;

namespace Application.Repository;

public interface IAssetRepository : IGenericRepository<Asset>
{
    Task<(List<Asset> Items, int TotalCount)> GetPagedAsync(
        AssetQueryRequest request);
    Task<Asset?> GetByIdWithDetailsAsync(Guid id);
}

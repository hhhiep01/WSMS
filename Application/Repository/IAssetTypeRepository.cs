using Application.Request.AssetType;
using Domain.Entity;

namespace Application.Repository;

public interface IAssetTypeRepository : IGenericRepository<AssetType>
{
    Task<(List<AssetType> Items, int TotalCount)> GetPagedAsync(
        AssetTypeQueryRequest request);
}

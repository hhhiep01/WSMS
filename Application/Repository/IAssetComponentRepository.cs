using Application.Request.AssetComponent;
using Domain.Entity;

namespace Application.Repository;

public interface IAssetComponentRepository : IGenericRepository<AssetComponent>
{
    Task<(List<AssetComponent> Items, int TotalCount)> GetPagedAsync(
        AssetComponentQueryRequest request);
    Task<AssetComponent?> GetByIdWithDetailsAsync(Guid id);
}

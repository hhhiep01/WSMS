using Application.Request.AssetComponent;
using Application.Response;

namespace Application.Interface;

public interface IAssetComponentService
{
    Task<ApiResponse> GetAllAsync(AssetComponentQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateAssetComponentRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateAssetComponentRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

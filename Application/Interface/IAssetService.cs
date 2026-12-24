using Application.Request.Asset;
using Application.Response;

namespace Application.Interface;

public interface IAssetService
{
    Task<ApiResponse> GetAllAsync(AssetQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateAssetRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateAssetRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

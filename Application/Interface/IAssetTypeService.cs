using Application.Request.AssetType;
using Application.Response;

namespace Application.Interface;

public interface IAssetTypeService
{
    Task<ApiResponse> GetAllAsync(AssetTypeQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateAssetTypeRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateAssetTypeRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

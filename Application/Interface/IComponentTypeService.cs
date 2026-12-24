using Application.Request.ComponentType;
using Application.Response;

namespace Application.Interface;

public interface IComponentTypeService
{
    Task<ApiResponse> GetAllAsync(ComponentTypeQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateComponentTypeRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateComponentTypeRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

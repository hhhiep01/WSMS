using Application.Request.WorkCategory;
using Application.Response;

namespace Application.Interface
{
    public interface IWorkCategoryService
    {
        Task<ApiResponse> GetAllAsync(WorkCategoryQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateWorkCategoryRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateWorkCategoryRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

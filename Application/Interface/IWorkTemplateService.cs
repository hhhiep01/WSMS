using Application.Request.WorkTemplate;
using Application.Response;

namespace Application.Interface
{
    public interface IWorkTemplateService
    {
        Task<ApiResponse> GetAllAsync();
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateWorkTemplateRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateWorkTemplateRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

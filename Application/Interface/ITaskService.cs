using Application.Request.Task;
using Application.Response;

namespace Application.Interface
{
    public interface ITaskService
    {
        Task<ApiResponse> GetAllAsync();
        Task<ApiResponse> GetMyTasksAsync();
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateTaskRequest request);
        Task<ApiResponse> StartAsync(Guid id);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateTaskRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

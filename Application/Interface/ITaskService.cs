using Application.Request.Task;
using Application.Response;

namespace Application.Interface
{
    public interface ITaskService
    {
        Task<ApiResponse> GetAllAsync(TaskQueryRequest request);
        Task<ApiResponse> GetMyTasksAsync(TaskQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateTaskRequest request);
        Task<ApiResponse> UpdateResultAsync(Guid id, UpdateTaskResultRequest request);
        Task<ApiResponse> StartAsync(Guid id);
        Task<ApiResponse> SubmitAsync(Guid id);
        Task<ApiResponse> CancelAsync(Guid id);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateTaskRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

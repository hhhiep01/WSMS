using Application.Request.Task;
using Application.Request.TaskEvaluation;
using Application.Response;

namespace Application.Interface
{
    public interface ITaskEvaluationService
    {
        Task<ApiResponse> GetWaitingEvaluationAsync(TaskQueryRequest request);
        Task<ApiResponse> EvaluateAsync(Guid taskId, EvaluateTaskRequest request);
        Task<ApiResponse> GetHistoryAsync(Guid taskId);
    }
}

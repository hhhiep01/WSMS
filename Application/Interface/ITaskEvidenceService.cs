using Application.Request.TaskEvidence;
using Application.Response;

namespace Application.Interface
{
    public interface ITaskEvidenceService
    {
        Task<ApiResponse> GetByTaskAsync(Guid taskId);
        Task<ApiResponse> CreateAsync(Guid taskId, CreateTaskEvidenceRequest request);
        Task<ApiResponse> UploadFileAsync(Guid taskId, UploadTaskEvidenceRequest request);
        Task<ApiResponse> UpdateAsync(Guid evidenceId, UpdateTaskEvidenceRequest request);
        Task<ApiResponse> DeleteAsync(Guid evidenceId);
        Task<ApiResponse> DownloadAsync(Guid evidenceId);
    }
}

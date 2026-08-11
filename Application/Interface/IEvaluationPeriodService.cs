using Application.Request.EvaluationPeriod;
using Application.Response;

namespace Application.Interface
{
    public interface IEvaluationPeriodService
    {
        Task<ApiResponse> GetAllAsync(EvaluationPeriodQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateEvaluationPeriodRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateEvaluationPeriodRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
        Task<ApiResponse> LockAsync(Guid id);
    }
}

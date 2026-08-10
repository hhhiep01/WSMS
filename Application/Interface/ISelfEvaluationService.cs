using Application.Request.SelfEvaluation;
using Application.Response;

namespace Application.Interface
{
    public interface ISelfEvaluationService
    {
        Task<ApiResponse> GetAsync(Guid periodId);
        Task<ApiResponse> SaveAsync(Guid periodId, SaveSelfEvaluationRequest request);
    }
}

using Application.Request.PeriodResult;
using Application.Response;

namespace Application.Interface
{
    public interface IPeriodResultService
    {
        Task<ApiResponse> GetMyResultAsync(Guid periodId);
        Task<ApiResponse> UpdateSelfProposalAsync(Guid periodId, UpdateSelfProposalRequest request);
        Task<ApiResponse> SubmitAsync(Guid periodId);
        Task<ApiResponse> GetSummaryAsync(Guid periodId, PeriodEvaluationSummaryQueryRequest request);
    }
}

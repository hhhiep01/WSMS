using Application.Request.PeriodReview;
using Application.Response;

namespace Application.Interface
{
    public interface IPeriodReviewService
    {
        Task<ApiResponse> GetEmployeesAsync(Guid periodId);
        Task<ApiResponse> GetEmployeeDetailAsync(Guid periodId, Guid userId);
        Task<ApiResponse> ReviewAsync(Guid periodId, Guid userId, ReviewPeriodResultRequest request);
    }
}

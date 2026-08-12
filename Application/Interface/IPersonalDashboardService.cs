using Application.Response;

namespace Application.Interface
{
    public interface IPersonalDashboardService
    {
        Task<ApiResponse> GetOverviewAsync(Guid? periodId);
        Task<ApiResponse> GetAttentionTasksAsync(Guid? periodId, int? limit);
    }
}

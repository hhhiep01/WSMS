using Application.Request.MaintenancePeriod;
using Application.Response;

namespace Application.Interface;

public interface IMaintenancePeriodService
{
    Task<ApiResponse> GetAllAsync(MaintenancePeriodQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateMaintenancePeriodRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateMaintenancePeriodRequest request);
    Task<ApiResponse> ChangeStatusAsync(
        Guid id,
        ChangeMaintenancePeriodStatusRequest request);
}

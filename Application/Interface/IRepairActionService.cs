using Application.Request.RepairAction;
using Application.Response;

namespace Application.Interface;

public interface IRepairActionService
{
    Task<ApiResponse> GetAllAsync(RepairActionQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateRepairActionRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateRepairActionRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

using Application.Request.RepairRecord;
using Application.Response;
namespace Application.Interface;

public interface IRepairRecordService
{
    Task<ApiResponse> GetAllAsync(RepairRecordQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateRepairRecordRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateRepairRecordRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

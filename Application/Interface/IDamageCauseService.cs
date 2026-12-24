using Application.Request.DamageCause;
using Application.Response;

namespace Application.Interface;

public interface IDamageCauseService
{
    Task<ApiResponse> GetAllAsync(DamageCauseQueryRequest request);
    Task<ApiResponse> GetByIdAsync(Guid id);
    Task<ApiResponse> CreateAsync(CreateDamageCauseRequest request);
    Task<ApiResponse> UpdateAsync(Guid id, UpdateDamageCauseRequest request);
    Task<ApiResponse> DeleteAsync(Guid id);
}

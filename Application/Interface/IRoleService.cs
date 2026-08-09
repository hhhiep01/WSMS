using Application.Request.Role;
using Application.Response;

namespace Application.Interface
{
    public interface IRoleService
    {
        Task<ApiResponse> GetAllAsync(RoleQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateRoleRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateRoleRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

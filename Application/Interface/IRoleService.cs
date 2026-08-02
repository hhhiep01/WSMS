using Application.Request.Role;
using Application.Response;

namespace Application.Interface
{
    public interface IRoleService
    {
        Task<ApiResponse> GetAllAsync();
        Task<ApiResponse> GetByIdAsync(int id);
        Task<ApiResponse> CreateAsync(CreateRoleRequest request);
        Task<ApiResponse> UpdateAsync(int id, UpdateRoleRequest request);
        Task<ApiResponse> DeleteAsync(int id);
    }
}

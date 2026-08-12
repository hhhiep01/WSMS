using Application.Request.UserAccount;
using Application.Response;

namespace Application.Interface
{
    public interface IUserAccountService
    {
        Task<ApiResponse> GetAllAsync(UserAccountQueryRequest request);
        Task<ApiResponse> GetByIdAsync(Guid id);
        Task<ApiResponse> CreateAsync(CreateUserAccountRequest request);
        Task<ApiResponse> ResetPasswordAsync(Guid userId, ResetPasswordRequest request);
        Task<ApiResponse> UpdateAsync(Guid id, UpdateUserAccountRequest request);
        Task<ApiResponse> DeleteAsync(Guid id);
    }
}

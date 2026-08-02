using Application.Request.UserAccount;
using Application.Response;

namespace Application.Interface
{
    public interface IUserAccountService
    {
        Task<ApiResponse> GetAllAsync();
        Task<ApiResponse> GetByIdAsync(int id);
        Task<ApiResponse> CreateAsync(CreateUserAccountRequest request);
        Task<ApiResponse> UpdateAsync(int id, UpdateUserAccountRequest request);
        Task<ApiResponse> DeleteAsync(int id);
    }
}

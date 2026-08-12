using Application.Request.UserAccount;
using Application.Response;

namespace Application.Interface
{
    public interface IAuthService
    {
        Task<ApiResponse> RegisterAsync(UserRegisterRequest userRequest);
        Task<ApiResponse> LoginAsync(LoginRequest request);
        Task<ApiResponse> ChangePasswordAsync(ChangePasswordRequest request);
        Task<ApiResponse> VerifyEmailAsync(Guid userId, string verificationCode);
        Task<ApiResponse> ResendVerificationCodeAsync(Guid userId);
    }
}

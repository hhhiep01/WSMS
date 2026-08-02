using Application.Request.UserAccount;
using Application.Response;

namespace Application.Interface
{
    public interface IAuthService
    {
        Task<ApiResponse> RegisterAsync(UserRegisterRequest userRequest);
        Task<ApiResponse> LoginAsync(LoginRequest request);
        Task<ApiResponse> VerifyEmailAsync(int userId, string verificationCode);
        Task<ApiResponse> ResendVerificationCodeAsync(int userId);
    }
}

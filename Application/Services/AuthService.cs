using Application.Interface;
using Application.Common;
using Application.Request.UserAccount;
using Application.Response;
using Application.Response.UserAccount;
using Domain;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Net;
using System.Security.Cryptography;

namespace Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly AppSetting _appSettings;
        private readonly IClaimService _claimService;

        public AuthService(
            IUnitOfWork unitOfWork,
            AppSetting appSettings,
            IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _appSettings = appSettings;
            _claimService = claimService;
        }

        public async Task<ApiResponse> RegisterAsync(UserRegisterRequest userRequest)
        {
            var response = new ApiResponse();

            if (userRequest.Password != userRequest.ConfirmPassword)
            {
                return response.SetBadRequest(message: "Confirm password is wrong");
            }

            var existingUser = await _unitOfWork.UserAccounts.GetAsync(x => x.Email == userRequest.Email);
            if (existingUser != null)
            {
                return response.SetBadRequest(message: "The email address is already registered");
            }

            if (userRequest.RoleId.HasValue)
            {
                var role = await _unitOfWork.Roles.GetAsync(x => x.Id == userRequest.RoleId.Value);
                if (role == null)
                {
                    return response.SetBadRequest(message: "Role not found");
                }

                if (!string.Equals(role.Code, "NV", StringComparison.OrdinalIgnoreCase))
                {
                    return response.SetBadRequest(
                        message: "Public registration only supports the NV role");
                }
            }

            PasswordHasher.CreateHash(userRequest.Password, out var passwordHash, out var passwordSalt);

            var user = new UserAccount
            {
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Email = userRequest.Email,
                FullName = userRequest.FullName,
                RoleId = userRequest.RoleId,
                MustChangePassword = false,
                PasswordChangedAt = null,
                TokenVersion = 0
            };

            await _unitOfWork.UserAccounts.AddAsync(user);
            await _unitOfWork.SaveChangeAsync();

            var verificationCode = GenerateVerificationCode();
            var emailVerification = new EmailVerification
            {
                UserId = user.Id,
                VerificationCode = verificationCode,
                ExpiresAt = VietnamTime.Now.AddMinutes(30),
                IsUsed = false
            };

            await _unitOfWork.EmailVerifications.AddAsync(emailVerification);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk(new
            {
                user.Id,
                verificationCode
            });
        }

        public async Task<ApiResponse> LoginAsync(LoginRequest request)
        {
            var response = new ApiResponse();
            var account = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Email == request.UserEmail && !x.IsDeleted,
                query => query.Include(x => x.Role));

            if (account == null
                || !PasswordHasher.Verify(request.Password, account.PasswordHash, account.PasswordSalt))
            {
                return response.SetBadRequest(message: "Email or password is wrong");
            }

            return response.SetOk(new LoginResponse
            {
                Token = CreateToken(account),
                MustChangePassword = account.MustChangePassword
            });
        }

        public async Task<ApiResponse> ChangePasswordAsync(ChangePasswordRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetApiResponse(
                    HttpStatusCode.Unauthorized,
                    false,
                    "User claim not found");
            }

            var account = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id && !x.IsDeleted);
            if (account == null)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Account is not available");
            }

            if (!PasswordHasher.Verify(
                request.CurrentPassword,
                account.PasswordHash,
                account.PasswordSalt))
            {
                return response.SetBadRequest(message: "Current password is incorrect");
            }

            if (PasswordHasher.Verify(
                request.NewPassword,
                account.PasswordHash,
                account.PasswordSalt))
            {
                return response.SetBadRequest(
                    message: "New password must be different from current password");
            }

            PasswordHasher.CreateHash(
                request.NewPassword,
                out var passwordHash,
                out var passwordSalt);
            account.PasswordHash = passwordHash;
            account.PasswordSalt = passwordSalt;
            account.MustChangePassword = false;
            account.PasswordChangedAt = VietnamTime.Now;
            account.TokenVersion++;
            account.ModifiedDate = VietnamTime.Now;
            account.ModifiedBy = account.Id;

            try
            {
                await _unitOfWork.SaveChangeAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Conflict,
                    false,
                    "Password was changed by another request. Please log in again.");
            }

            return response.SetOk("Change password successfully");
        }

        public async Task<ApiResponse> VerifyEmailAsync(Guid userId, string verificationCode)
        {
            var response = new ApiResponse();
            var verificationRecord = await _unitOfWork.EmailVerifications.GetAsync(
                x => x.UserId == userId && x.VerificationCode == verificationCode && !x.IsUsed);

            if (verificationRecord == null)
            {
                return response.SetBadRequest(message: "Invalid or expired verification code");
            }

            if (verificationRecord.ExpiresAt < VietnamTime.Now)
            {
                return response.SetBadRequest(message: "The verification code has expired");
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == userId);
            if (user == null)
            {
                return response.SetBadRequest(message: "User not found");
            }

            verificationRecord.IsUsed = true;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Email verified successfully");
        }

        public async Task<ApiResponse> ResendVerificationCodeAsync(Guid userId)
        {
            var response = new ApiResponse();
            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == userId);
            if (user == null)
            {
                return response.SetBadRequest(message: "User not found");
            }

            var oldCodes = await _unitOfWork.EmailVerifications.GetAllAsync(x => x.UserId == userId && !x.IsUsed);
            foreach (var code in oldCodes)
            {
                code.IsUsed = true;
            }

            var newCode = GenerateVerificationCode();
            await _unitOfWork.EmailVerifications.AddAsync(new EmailVerification
            {
                UserId = userId,
                VerificationCode = newCode,
                ExpiresAt = VietnamTime.Now.AddMinutes(30),
                IsUsed = false
            });
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk(new
            {
                userId,
                verificationCode = newCode
            });
        }

        private string CreateToken(UserAccount user)
        {
            var fullName = user.FullName ?? string.Empty;
            List<Claim> claims =
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("Role", user.Role?.Code ?? string.Empty),
                new Claim(ClaimTypes.Role, user.Role?.Code ?? string.Empty),
                new Claim("Email", user.Email ?? string.Empty),
                new Claim("UserId", user.Id.ToString()),
                new Claim("FullName", fullName),
                new Claim("TokenVersion", user.TokenVersion.ToString()),
                new Claim(ClaimTypes.Name, fullName)
            ];

            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_appSettings.SecretToken.Value));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);
            var token = new JwtSecurityToken(
                claims: claims,
                issuer: _appSettings.SecretToken.Issuer,
                audience: _appSettings.SecretToken.Audience,
                expires: DateTime.UtcNow.AddMinutes(_appSettings.SecretToken.ExpirationMinutes),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateVerificationCode()
        {
            return RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        }
    }
}

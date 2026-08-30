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

namespace Application.Services
{
    public class AuthService : IAuthService
    {
        private const string DefaultRoleCode = "USER";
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

            var normalizedEmail = userRequest.Email.Trim().ToLowerInvariant();
            var existingUser = await _unitOfWork.UserAccounts.GetAsync(x => x.Email == normalizedEmail);
            if (existingUser != null)
            {
                return response.SetBadRequest(message: "The email address is already registered");
            }

            Role? role;
            if (userRequest.RoleId.HasValue)
            {
                role = await _unitOfWork.Roles.GetAsync(
                    x => x.Id == userRequest.RoleId.Value && !x.IsDeleted && x.IsActive);
                if (role == null)
                {
                    return response.SetBadRequest(message: "Role not found");
                }

                if (!string.Equals(role.Code, DefaultRoleCode, StringComparison.OrdinalIgnoreCase))
                {
                    return response.SetBadRequest(
                        message: $"Public registration only supports the {DefaultRoleCode} role");
                }
            }
            else
            {
                role = await _unitOfWork.Roles.GetAsync(
                    x => x.Code == DefaultRoleCode && !x.IsDeleted && x.IsActive);
                if (role == null)
                {
                    return response.SetBadRequest(message: "Default user role is not configured");
                }
            }

            PasswordHasher.CreateHash(userRequest.Password, out var passwordHash, out var passwordSalt);

            var user = new UserAccount
            {
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Email = normalizedEmail,
                FullName = userRequest.FullName.Trim(),
                RoleId = role.Id,
                IsActive = true,
                MustChangePassword = false,
                PasswordChangedAt = null,
                TokenVersion = 0
            };

            await _unitOfWork.UserAccounts.AddAsync(user);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk(new { user.Id });
        }

        public async Task<ApiResponse> LoginAsync(LoginRequest request)
        {
            var response = new ApiResponse();
            var normalizedEmail = request.UserEmail.Trim().ToLowerInvariant();
            var account = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Email == normalizedEmail && !x.IsDeleted && x.IsActive,
                query => query.Include(x => x.Role));

            if (account == null
                || account.Role == null
                || account.Role.IsDeleted
                || !account.Role.IsActive
                || !PasswordHasher.Verify(request.Password, account.PasswordHash, account.PasswordSalt))
            {
                return response.SetBadRequest(message: "Email or password is wrong");
            }

            account.LastLoginAt = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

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

    }
}

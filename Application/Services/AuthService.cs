using Application.Interface;
using Application.Request.UserAccount;
using Application.Response;
using Domain;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly AppSetting _appSettings;

        public AuthService(IUnitOfWork unitOfWork, AppSetting appSettings)
        {
            _unitOfWork = unitOfWork;
            _appSettings = appSettings;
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
            }

            CreatePasswordHash(userRequest.Password, out var passwordHash, out var passwordSalt);

            var user = new UserAccount
            {
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt,
                Email = userRequest.Email,
                FirstName = userRequest.FirstName,
                LastName = userRequest.LastName,
                RoleId = userRequest.RoleId,
                IsEmailVerified = false
            };

            await _unitOfWork.UserAccounts.AddAsync(user);
            await _unitOfWork.SaveChangeAsync();

            var verificationCode = GenerateVerificationCode();
            var emailVerification = new EmailVerification
            {
                UserId = user.Id,
                VerificationCode = verificationCode,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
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
                x => x.Email == request.UserEmail,
                query => query.Include(x => x.Role));

            if (account == null || !VerifyPasswordHash(request.Password, account.PasswordHash, account.PasswordSalt))
            {
                return response.SetBadRequest(message: "Email or password is wrong");
            }

            if (!account.IsEmailVerified)
            {
                return response.SetBadRequest(message: "Please verify your email");
            }

            return response.SetOk(CreateToken(account));
        }

        public async Task<ApiResponse> VerifyEmailAsync(int userId, string verificationCode)
        {
            var response = new ApiResponse();
            var verificationRecord = await _unitOfWork.EmailVerifications.GetAsync(
                x => x.UserId == userId && x.VerificationCode == verificationCode && !x.IsUsed);

            if (verificationRecord == null)
            {
                return response.SetBadRequest(message: "Invalid or expired verification code");
            }

            if (verificationRecord.ExpiresAt < DateTime.UtcNow)
            {
                return response.SetBadRequest(message: "The verification code has expired");
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == userId);
            if (user == null)
            {
                return response.SetBadRequest(message: "User not found");
            }

            verificationRecord.IsUsed = true;
            user.IsEmailVerified = true;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Email verified successfully");
        }

        public async Task<ApiResponse> ResendVerificationCodeAsync(int userId)
        {
            var response = new ApiResponse();
            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == userId);
            if (user == null)
            {
                return response.SetBadRequest(message: "User not found");
            }

            if (user.IsEmailVerified)
            {
                return response.SetBadRequest(message: "Email is already verified");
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
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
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
            var fullName = $"{user.FirstName} {user.LastName}".Trim();
            List<Claim> claims =
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("Role", user.Role?.Name ?? string.Empty),
                new Claim(ClaimTypes.Role, user.Role?.Name ?? string.Empty),
                new Claim("Email", user.Email ?? string.Empty),
                new Claim("UserId", user.Id.ToString()),
                new Claim("FullName", fullName),
                new Claim(ClaimTypes.Name, fullName)
            ];

            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_appSettings.SecretToken.Value));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);
            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddDays(1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            using var hmac = new HMACSHA512();
            passwordSalt = hmac.Key;
            passwordHash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
        }

        private static bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt)
        {
            using var hmac = new HMACSHA512(passwordSalt);
            var computedHash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return computedHash.SequenceEqual(passwordHash);
        }

        private static string GenerateVerificationCode()
        {
            return RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        }
    }
}

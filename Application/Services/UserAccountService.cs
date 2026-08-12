using Application.Interface;
using Application.Common;
using Application.Request.UserAccount;
using Application.Response;
using Application.Response.UserAccount;
using AutoMapper;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class UserAccountService : IUserAccountService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IClaimService _claimService;

        public UserAccountService(IUnitOfWork unitOfWork, IMapper mapper, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetAllAsync(UserAccountQueryRequest request)
        {
            var response = new ApiResponse();
            var (users, totalCount) = await _unitOfWork.UserAccounts.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<UserAccountResponse>>(users);

            return response.SetOk(new PagedResult<UserAccountResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var user = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Role)
                    .Include(x => x.Organization));

            return user == null
                ? response.SetNotFound(message: "User not found")
                : response.SetOk(_mapper.Map<UserAccountResponse>(user));
        }

        public async Task<ApiResponse> CreateAsync(CreateUserAccountRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "You don't have permission to create account");
            }

            if (!IsAdmin(claim.Role))
            {
                return response.SetBadRequest(message: "You don't have permission to create account");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return response.SetBadRequest(message: "Password is required");
            }

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var existingUser = await _unitOfWork.UserAccounts.GetAsync(x => x.Email == request.Email);
                if (existingUser != null)
                {
                    return response.SetBadRequest(message: "Email already exists");
                }
            }

            var roleCheck = await ValidateRoleAsync(request.RoleId);
            if (roleCheck != null)
            {
                return roleCheck;
            }

            var organizationCheck = await ValidateOrganizationAsync(request.OrganizationId);
            if (organizationCheck != null)
            {
                return organizationCheck;
            }

            var user = _mapper.Map<UserAccount>(request);
            PasswordHasher.CreateHash(request.Password, out var passwordHash, out var passwordSalt);
            user.PasswordHash = passwordHash;
            user.PasswordSalt = passwordSalt;
            user.MustChangePassword = true;
            user.PasswordChangedAt = null;
            user.TokenVersion = 0;

            await _unitOfWork.UserAccounts.AddAsync(user);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create user account successfully");
        }

        public async Task<ApiResponse> ResetPasswordAsync(
            Guid userId,
            ResetPasswordRequest request)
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

            if (!IsAdmin(claim.Role))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Only ADMIN can reset passwords");
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == userId && !x.IsDeleted);
            if (user == null)
            {
                return response.SetNotFound(message: "User not found");
            }

            PasswordHasher.CreateHash(
                request.NewPassword,
                out var passwordHash,
                out var passwordSalt);
            user.PasswordHash = passwordHash;
            user.PasswordSalt = passwordSalt;
            user.MustChangePassword = true;
            user.PasswordChangedAt = null;
            user.TokenVersion++;
            user.ModifiedDate = VietnamTime.Now;
            user.ModifiedBy = claim.Id;

            try
            {
                await _unitOfWork.SaveChangeAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Conflict,
                    false,
                    "Password was reset by another request. Please retry.");
            }

            return response.SetOk("Reset password successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateUserAccountRequest request)
        {
            var response = new ApiResponse();
            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == id);
            if (user == null)
            {
                return response.SetNotFound(message: "User not found");
            }

            if (!string.IsNullOrWhiteSpace(request.Email) && request.Email != user.Email)
            {
                var existingUser = await _unitOfWork.UserAccounts.GetAsync(x => x.Email == request.Email);
                if (existingUser != null)
                {
                    return response.SetBadRequest(message: "Email already exists");
                }
            }

            var roleCheck = await ValidateRoleAsync(request.RoleId);
            if (roleCheck != null)
            {
                return roleCheck;
            }

            var organizationCheck = await ValidateOrganizationAsync(request.OrganizationId);
            if (organizationCheck != null)
            {
                return organizationCheck;
            }

            _mapper.Map(request, user);
            user.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update user account successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == id);
            if (user == null)
            {
                return response.SetNotFound(message: "User not found");
            }

            await _unitOfWork.UserAccounts.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete user account successfully");
        }

        private async Task<ApiResponse?> ValidateRoleAsync(Guid? roleId)
        {
            if (!roleId.HasValue)
            {
                return null;
            }

            var role = await _unitOfWork.Roles.GetAsync(x => x.Id == roleId.Value);
            return role == null
                ? new ApiResponse().SetBadRequest(message: "Role not found")
                : null;
        }

        private async Task<ApiResponse?> ValidateOrganizationAsync(Guid? organizationId)
        {
            if (!organizationId.HasValue)
            {
                return null;
            }

            var organization = await _unitOfWork.Organizations.GetAsync(x => x.Id == organizationId.Value);
            return organization == null
                ? new ApiResponse().SetBadRequest(message: "Organization not found")
                : null;
        }

        private static bool IsAdmin(string? role)
        {
            return string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase);
        }
    }
}

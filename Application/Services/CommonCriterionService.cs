using Application.Common;
using Application.Interface;
using Application.Request.CommonCriterion;
using Application.Response;
using Application.Response.CommonCriterion;
using AutoMapper;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services
{
    public class CommonCriterionService : ICommonCriterionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IClaimService _claimService;

        public CommonCriterionService(IUnitOfWork unitOfWork, IMapper mapper, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetAllAsync(CommonCriterionQueryRequest request)
        {
            var response = new ApiResponse();
            var (criteria, totalCount) = await _unitOfWork.CommonCriteria.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<CommonCriterionResponse>>(criteria);

            return response.SetOk(new PagedResult<CommonCriterionResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var criterion = await _unitOfWork.CommonCriteria.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Organization)
                    .Include(x => x.Parent));

            return criterion == null
                ? response.SetNotFound(message: "Common criterion not found")
                : response.SetOk(_mapper.Map<CommonCriterionResponse>(criterion));
        }

        public async Task<ApiResponse> CreateAsync(CreateCommonCriterionRequest request)
        {
            var response = new ApiResponse();
            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.ParentId, request.Code, request.Content, request.MaxScore, request.CriterionType);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var permissionResponse = await ValidateManagePermissionAsync(request.OrganizationId);
            if (permissionResponse != null)
            {
                return permissionResponse;
            }

            var criterionCode = request.Code.Trim();
            var existingCriterion = await _unitOfWork.CommonCriteria.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Code == criterionCode);
            if (existingCriterion != null)
            {
                return response.SetBadRequest(message: "Common criterion code already exists in this organization");
            }

            var criterion = _mapper.Map<CommonCriterion>(request);
            await _unitOfWork.CommonCriteria.AddAsync(criterion);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create common criterion successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateCommonCriterionRequest request)
        {
            var response = new ApiResponse();
            var criterion = await _unitOfWork.CommonCriteria.GetAsync(x => x.Id == id);
            if (criterion == null)
            {
                return response.SetNotFound(message: "Common criterion not found");
            }

            if (request.ParentId == id)
            {
                return response.SetBadRequest(message: "Parent cannot reference itself");
            }

            var currentPermissionResponse = await ValidateManagePermissionAsync(criterion.OrganizationId);
            if (currentPermissionResponse != null)
            {
                return currentPermissionResponse;
            }

            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.ParentId, request.Code, request.Content, request.MaxScore, request.CriterionType);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var permissionResponse = await ValidateManagePermissionAsync(request.OrganizationId);
            if (permissionResponse != null)
            {
                return permissionResponse;
            }

            if (await HasParentCycleAsync(id, request.ParentId))
            {
                return response.SetBadRequest(message: "Parent creates a criterion cycle");
            }

            var criterionCode = request.Code.Trim();
            var existingCriterion = await _unitOfWork.CommonCriteria.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Code == criterionCode && x.Id != id);
            if (existingCriterion != null)
            {
                return response.SetBadRequest(message: "Common criterion code already exists in this organization");
            }

            _mapper.Map(request, criterion);
            criterion.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update common criterion successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var criterion = await _unitOfWork.CommonCriteria.GetAsync(x => x.Id == id);
            if (criterion == null)
            {
                return response.SetNotFound(message: "Common criterion not found");
            }

            var permissionResponse = await ValidateManagePermissionAsync(criterion.OrganizationId);
            if (permissionResponse != null)
            {
                return permissionResponse;
            }

            var hasChildren = await _unitOfWork.CommonCriteria.GetAsync(x => x.ParentId == id);
            if (hasChildren != null)
            {
                criterion.IsActive = false;
                criterion.ModifiedDate = VietnamTime.Now;
                await _unitOfWork.SaveChangeAsync();

                return response.SetOk("Delete common criterion successfully");
            }

            await _unitOfWork.CommonCriteria.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete common criterion successfully");
        }

        private async Task<ApiResponse?> ValidateRequestAsync(
            Guid organizationId,
            Guid? parentId,
            string code,
            string content,
            decimal maxScore,
            CriterionType criterionType)
        {
            if (organizationId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Organization is required");
            }

            var organization = await _unitOfWork.Organizations.GetAsync(x => x.Id == organizationId);
            if (organization == null)
            {
                return new ApiResponse().SetBadRequest(message: "Organization not found");
            }

            if (parentId.HasValue)
            {
                var parent = await _unitOfWork.CommonCriteria.GetAsync(x => x.Id == parentId.Value);
                if (parent == null)
                {
                    return new ApiResponse().SetBadRequest(message: "Parent criterion not found");
                }

                if (parent.OrganizationId != organizationId)
                {
                    return new ApiResponse().SetBadRequest(message: "Parent criterion must belong to the same organization");
                }
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                return new ApiResponse().SetBadRequest(message: "Common criterion code is required");
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                return new ApiResponse().SetBadRequest(message: "Common criterion content is required");
            }

            if (maxScore < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Max score must be greater than or equal to 0");
            }

            if (criterionType == CriterionType.ITEM && maxScore <= 0)
            {
                return new ApiResponse().SetBadRequest(message: "Item criterion max score must be greater than 0");
            }

            return null;
        }

        private async Task<ApiResponse?> ValidateManagePermissionAsync(Guid organizationId)
        {
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return new ApiResponse().SetBadRequest(message: "User claim not found");
            }

            if (string.Equals(claim.Role, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (!string.Equals(claim.Role, "TP", StringComparison.OrdinalIgnoreCase))
            {
                return new ApiResponse().SetBadRequest(message: "You don't have permission to manage common criteria");
            }

            var currentUser = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == claim.Id);
            if (currentUser == null)
            {
                return new ApiResponse().SetBadRequest(message: "Current user not found");
            }

            return currentUser.OrganizationId == organizationId
                ? null
                : new ApiResponse().SetBadRequest(message: "You can only manage common criteria in your organization");
        }

        private async Task<bool> HasParentCycleAsync(Guid id, Guid? parentId)
        {
            var visitedIds = new HashSet<Guid>();
            var currentParentId = parentId;

            while (currentParentId.HasValue)
            {
                if (currentParentId.Value == id || !visitedIds.Add(currentParentId.Value))
                {
                    return true;
                }

                var parent = await _unitOfWork.CommonCriteria.GetAsync(x => x.Id == currentParentId.Value);
                currentParentId = parent?.ParentId;
            }

            return false;
        }
    }
}

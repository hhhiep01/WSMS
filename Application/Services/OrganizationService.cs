using Application.Interface;
using Application.Common;
using Application.Request.Organization;
using Application.Response;
using Application.Response.Organization;
using AutoMapper;
using Domain.Entity;

namespace Application.Services
{
    public class OrganizationService : IOrganizationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public OrganizationService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync(OrganizationQueryRequest request)
        {
            var response = new ApiResponse();
            var (organizations, totalCount) = await _unitOfWork.Organizations.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<OrganizationResponse>>(organizations);

            return response.SetOk(new PagedResult<OrganizationResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var organization = await _unitOfWork.Organizations.GetAsync(x => x.Id == id);

            return organization == null
                ? response.SetNotFound(message: "Organization not found")
                : response.SetOk(_mapper.Map<OrganizationResponse>(organization));
        }

        public async Task<ApiResponse> CreateAsync(CreateOrganizationRequest request)
        {
            var response = new ApiResponse();
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return response.SetBadRequest(message: "Organization code is required");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return response.SetBadRequest(message: "Organization name is required");
            }

            var organizationCode = request.Code.Trim();
            var organizationName = request.Name.Trim();
            var existingOrganization = await _unitOfWork.Organizations.GetAsync(
                x => x.Code == organizationCode || x.Name == organizationName);
            if (existingOrganization != null)
            {
                return response.SetBadRequest(message: existingOrganization.Code == organizationCode
                    ? "Organization code already exists"
                    : "Organization name already exists");
            }

            var organization = _mapper.Map<Organization>(request);
            await _unitOfWork.Organizations.AddAsync(organization);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create organization successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateOrganizationRequest request)
        {
            var response = new ApiResponse();
            var organization = await _unitOfWork.Organizations.GetAsync(x => x.Id == id);
            if (organization == null)
            {
                return response.SetNotFound(message: "Organization not found");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return response.SetBadRequest(message: "Organization code is required");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return response.SetBadRequest(message: "Organization name is required");
            }

            var organizationCode = request.Code.Trim();
            var organizationName = request.Name.Trim();
            var existingOrganization = await _unitOfWork.Organizations.GetAsync(
                x => (x.Code == organizationCode || x.Name == organizationName) && x.Id != id);
            if (existingOrganization != null)
            {
                return response.SetBadRequest(message: existingOrganization.Code == organizationCode
                    ? "Organization code already exists"
                    : "Organization name already exists");
            }

            _mapper.Map(request, organization);
            organization.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update organization successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var organization = await _unitOfWork.Organizations.GetAsync(x => x.Id == id);
            if (organization == null)
            {
                return response.SetNotFound(message: "Organization not found");
            }

            var hasUsers = await _unitOfWork.UserAccounts.GetAsync(x => x.OrganizationId == id);
            if (hasUsers != null)
            {
                return response.SetBadRequest(message: "Organization has users and cannot be deleted");
            }

            await _unitOfWork.Organizations.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete organization successfully");
        }
    }
}

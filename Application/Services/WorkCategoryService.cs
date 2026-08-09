using Application.Common;
using Application.Interface;
using Application.Request.WorkCategory;
using Application.Response;
using Application.Response.WorkCategory;
using AutoMapper;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Application.Services
{
    public class WorkCategoryService : IWorkCategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public WorkCategoryService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync(WorkCategoryQueryRequest request)
        {
            var response = new ApiResponse();
            var (workCategories, totalCount) = await _unitOfWork.WorkCategories.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<WorkCategoryResponse>>(workCategories);

            return response.SetOk(new PagedResult<WorkCategoryResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var workCategory = await _unitOfWork.WorkCategories.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Organization));

            return workCategory == null
                ? response.SetNotFound(message: "Work category not found")
                : response.SetOk(_mapper.Map<WorkCategoryResponse>(workCategory));
        }

        public async Task<ApiResponse> CreateAsync(CreateWorkCategoryRequest request)
        {
            var response = new ApiResponse();
            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.Code, request.Name);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var categoryCode = request.Code.Trim();
            var existingCategory = await _unitOfWork.WorkCategories.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Code == categoryCode);
            if (existingCategory != null)
            {
                return response.SetBadRequest(message: "Work category code already exists in this organization");
            }

            var workCategory = _mapper.Map<WorkCategory>(request);
            await _unitOfWork.WorkCategories.AddAsync(workCategory);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create work category successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateWorkCategoryRequest request)
        {
            var response = new ApiResponse();
            var workCategory = await _unitOfWork.WorkCategories.GetAsync(x => x.Id == id);
            if (workCategory == null)
            {
                return response.SetNotFound(message: "Work category not found");
            }

            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.Code, request.Name);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var categoryCode = request.Code.Trim();
            var existingCategory = await _unitOfWork.WorkCategories.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Code == categoryCode && x.Id != id);
            if (existingCategory != null)
            {
                return response.SetBadRequest(message: "Work category code already exists in this organization");
            }

            _mapper.Map(request, workCategory);
            workCategory.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update work category successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var workCategory = await _unitOfWork.WorkCategories.GetAsync(x => x.Id == id);
            if (workCategory == null)
            {
                return response.SetNotFound(message: "Work category not found");
            }

            await _unitOfWork.WorkCategories.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete work category successfully");
        }

        private async Task<ApiResponse?> ValidateRequestAsync(Guid organizationId, string code, string name)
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

            if (string.IsNullOrWhiteSpace(code))
            {
                return new ApiResponse().SetBadRequest(message: "Work category code is required");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ApiResponse().SetBadRequest(message: "Work category name is required");
            }

            return null;
        }
    }
}

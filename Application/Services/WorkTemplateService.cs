using Application.Common;
using Application.Interface;
using Application.Request.WorkTemplate;
using Application.Response;
using Application.Response.WorkTemplate;
using AutoMapper;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Application.Services
{
    public class WorkTemplateService : IWorkTemplateService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public WorkTemplateService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync()
        {
            var response = new ApiResponse();
            var workTemplates = await _unitOfWork.WorkTemplates.GetAllAsync(
                null,
                query => query.Include(x => x.WorkCategory)
                    .ThenInclude(x => x.Organization));

            return response.SetOk(_mapper.Map<IEnumerable<WorkTemplateResponse>>(workTemplates));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var workTemplate = await _unitOfWork.WorkTemplates.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.WorkCategory)
                    .ThenInclude(x => x.Organization));

            return workTemplate == null
                ? response.SetNotFound(message: "Work template not found")
                : response.SetOk(_mapper.Map<WorkTemplateResponse>(workTemplate));
        }

        public async Task<ApiResponse> CreateAsync(CreateWorkTemplateRequest request)
        {
            var response = new ApiResponse();
            var validationResponse = await ValidateRequestAsync(request.WorkCategoryId, request.Name, request.WorkType, request.BaseScore, request.DifficultyPercent);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var templateName = request.Name.Trim();
            var existingTemplate = await _unitOfWork.WorkTemplates.GetAsync(
                x => x.WorkCategoryId == request.WorkCategoryId && x.Name == templateName);
            if (existingTemplate != null)
            {
                return response.SetBadRequest(message: "Work template name already exists in this work category");
            }

            var workTemplate = _mapper.Map<WorkTemplate>(request);
            await _unitOfWork.WorkTemplates.AddAsync(workTemplate);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create work template successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateWorkTemplateRequest request)
        {
            var response = new ApiResponse();
            var workTemplate = await _unitOfWork.WorkTemplates.GetAsync(x => x.Id == id);
            if (workTemplate == null)
            {
                return response.SetNotFound(message: "Work template not found");
            }

            var validationResponse = await ValidateRequestAsync(request.WorkCategoryId, request.Name, request.WorkType, request.BaseScore, request.DifficultyPercent);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var templateName = request.Name.Trim();
            var existingTemplate = await _unitOfWork.WorkTemplates.GetAsync(
                x => x.WorkCategoryId == request.WorkCategoryId && x.Name == templateName && x.Id != id);
            if (existingTemplate != null)
            {
                return response.SetBadRequest(message: "Work template name already exists in this work category");
            }

            _mapper.Map(request, workTemplate);
            workTemplate.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update work template successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var workTemplate = await _unitOfWork.WorkTemplates.GetAsync(x => x.Id == id);
            if (workTemplate == null)
            {
                return response.SetNotFound(message: "Work template not found");
            }

            await _unitOfWork.WorkTemplates.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete work template successfully");
        }

        private async Task<ApiResponse?> ValidateRequestAsync(Guid workCategoryId, string name, string workType, decimal baseScore, decimal difficultyPercent)
        {
            if (workCategoryId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Work category is required");
            }

            var workCategory = await _unitOfWork.WorkCategories.GetAsync(x => x.Id == workCategoryId);
            if (workCategory == null)
            {
                return new ApiResponse().SetBadRequest(message: "Work category not found");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ApiResponse().SetBadRequest(message: "Work template name is required");
            }

            if (string.IsNullOrWhiteSpace(workType))
            {
                return new ApiResponse().SetBadRequest(message: "Work type is required");
            }

            if (baseScore < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Base score must be greater than or equal to 0");
            }

            if (difficultyPercent < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Difficulty percent must be greater than or equal to 0");
            }

            return null;
        }
    }
}

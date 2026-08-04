using Application.Common;
using Application.Interface;
using Application.Request.EvaluationPeriod;
using Application.Response;
using Application.Response.EvaluationPeriod;
using AutoMapper;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Application.Services
{
    public class EvaluationPeriodService : IEvaluationPeriodService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public EvaluationPeriodService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync()
        {
            var response = new ApiResponse();
            var evaluationPeriods = await _unitOfWork.EvaluationPeriods.GetAllAsync(
                null,
                query => query.Include(x => x.Organization));

            return response.SetOk(_mapper.Map<IEnumerable<EvaluationPeriodResponse>>(evaluationPeriods));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var evaluationPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Organization));

            return evaluationPeriod == null
                ? response.SetNotFound(message: "Evaluation period not found")
                : response.SetOk(_mapper.Map<EvaluationPeriodResponse>(evaluationPeriod));
        }

        public async Task<ApiResponse> CreateAsync(CreateEvaluationPeriodRequest request)
        {
            var response = new ApiResponse();
            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.Name, request.StartDate, request.EndDate);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var periodName = request.Name.Trim();
            var existingPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Name == periodName);
            if (existingPeriod != null)
            {
                return response.SetBadRequest(message: "Evaluation period name already exists in this organization");
            }

            var evaluationPeriod = _mapper.Map<EvaluationPeriod>(request);
            await _unitOfWork.EvaluationPeriods.AddAsync(evaluationPeriod);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create evaluation period successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateEvaluationPeriodRequest request)
        {
            var response = new ApiResponse();
            var evaluationPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == id);
            if (evaluationPeriod == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            var validationResponse = await ValidateRequestAsync(request.OrganizationId, request.Name, request.StartDate, request.EndDate);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var periodName = request.Name.Trim();
            var existingPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(
                x => x.OrganizationId == request.OrganizationId && x.Name == periodName && x.Id != id);
            if (existingPeriod != null)
            {
                return response.SetBadRequest(message: "Evaluation period name already exists in this organization");
            }

            _mapper.Map(request, evaluationPeriod);
            evaluationPeriod.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update evaluation period successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var evaluationPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == id);
            if (evaluationPeriod == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            await _unitOfWork.EvaluationPeriods.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete evaluation period successfully");
        }

        private async Task<ApiResponse?> ValidateRequestAsync(Guid organizationId, string name, DateOnly startDate, DateOnly endDate)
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

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ApiResponse().SetBadRequest(message: "Evaluation period name is required");
            }

            if (endDate < startDate)
            {
                return new ApiResponse().SetBadRequest(message: "End date must be greater than or equal to start date");
            }

            return null;
        }
    }
}

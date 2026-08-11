using Application.Common;
using Application.Interface;
using Application.Request.EvaluationPeriod;
using Application.Response;
using Application.Response.EvaluationPeriod;
using AutoMapper;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class EvaluationPeriodService : IEvaluationPeriodService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IClaimService _claimService;

        public EvaluationPeriodService(IUnitOfWork unitOfWork, IMapper mapper, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetAllAsync(EvaluationPeriodQueryRequest request)
        {
            var response = new ApiResponse();
            var (evaluationPeriods, totalCount) = await _unitOfWork.EvaluationPeriods.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<EvaluationPeriodResponse>>(evaluationPeriods);

            return response.SetOk(new PagedResult<EvaluationPeriodResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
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
            var enumValidationResponse = ValidateEnumRequest(request.PeriodType, request.Status);
            if (enumValidationResponse != null)
            {
                return enumValidationResponse;
            }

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
            try
            {
                var evaluationPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == id);
                if (evaluationPeriod == null)
                {
                    return response.SetNotFound(message: "Evaluation period not found");
                }

                var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(evaluationPeriod);
                if (lockResponse != null)
                {
                    return lockResponse;
                }

                if (request.Status == PeriodStatus.LOCKED)
                {
                    return response.SetBadRequest(message: "Use the lock endpoint to lock an evaluation period");
                }

                var enumValidationResponse = ValidateEnumRequest(request.PeriodType, request.Status);
                if (enumValidationResponse != null)
                {
                    return enumValidationResponse;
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

                Console.WriteLine($"Status request: {request.Status}");
                _mapper.Map(request, evaluationPeriod);
                Console.WriteLine($"Status entity: {evaluationPeriod.Status}");

                evaluationPeriod.ModifiedDate = VietnamTime.Now;
                await _unitOfWork.SaveChangeAsync();

                return response.SetOk("Update evaluation period successfully");
            }
            catch (DbUpdateException ex)
            {
                return response.SetBadRequest(message: $"Database update failed: {ex.Message}. Details: {ex.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                return response.SetBadRequest(message: $"Update evaluation period failed: {ex.Message}. Details: {ex.InnerException?.Message}");
            }
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var evaluationPeriod = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == id);
            if (evaluationPeriod == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(evaluationPeriod);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            await _unitOfWork.EvaluationPeriods.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete evaluation period successfully");
        }

        public async Task<ApiResponse> LockAsync(Guid id)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetApiResponse(HttpStatusCode.Unauthorized, false, "User claim not found");
            }

            var manager = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (manager == null)
            {
                return response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user was not found");
            }

            var isAdmin = string.Equals(manager.Role?.Code, "ADMIN", StringComparison.OrdinalIgnoreCase);
            var isTeamLead = string.Equals(manager.Role?.Code, "TP", StringComparison.OrdinalIgnoreCase);
            if (!isAdmin && !isTeamLead)
            {
                return response.SetApiResponse(HttpStatusCode.Forbidden, false, "Only ADMIN or TP can lock evaluation periods");
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == id);
            if (period == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            if (!isAdmin && manager.OrganizationId != period.OrganizationId)
            {
                return response.SetApiResponse(HttpStatusCode.Forbidden, false, "You can only lock evaluation periods in your organization");
            }

            if (period.Status == PeriodStatus.LOCKED)
            {
                return response.SetBadRequest(message: "Evaluation period is already locked.");
            }

            if (period.Status != PeriodStatus.EVALUATING)
            {
                return response.SetBadRequest(message: "Only EVALUATING periods can be locked");
            }

            var results = await _unitOfWork.EmployeePeriodResults.GetAllAsync(
                x => x.PeriodId == id,
                pageIndex: 1,
                pageSize: int.MaxValue);
            var pendingCount = results.Count(x =>
                x.Status == EmployeeEvaluationStatus.DRAFT
                || x.Status == EmployeeEvaluationStatus.SUBMITTED);
            if (pendingCount > 0)
            {
                return response.SetBadRequest(
                    message: $"Cannot lock evaluation period because {pendingCount} employee results are still pending review.");
            }

            var now = VietnamTime.Now;
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                period.Status = PeriodStatus.LOCKED;
                period.ModifiedDate = now;
                period.ModifiedBy = claim.Id;

                foreach (var result in results.Where(x => x.Status == EmployeeEvaluationStatus.REVIEWED))
                {
                    result.Status = EmployeeEvaluationStatus.LOCKED;
                    result.ModifiedDate = now;
                    result.ModifiedBy = claim.Id;
                }

                await _unitOfWork.SaveChangeAsync();
            });

            return response.SetOk("Lock evaluation period successfully");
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

        private static ApiResponse? ValidateEnumRequest(Domain.Enums.PeriodType? periodType, Domain.Enums.PeriodStatus? status)
        {
            if (!periodType.HasValue)
            {
                return new ApiResponse().SetBadRequest(message: "Period type is required");
            }

            if (!Enum.IsDefined(periodType.Value))
            {
                return new ApiResponse().SetBadRequest(message: $"Invalid periodType value: {(int)periodType.Value}");
            }

            if (!status.HasValue)
            {
                return new ApiResponse().SetBadRequest(message: "Status is required");
            }

            if (!Enum.IsDefined(status.Value))
            {
                return new ApiResponse().SetBadRequest(message: $"Invalid status value: {(int)status.Value}");
            }

            return null;
        }
    }

}

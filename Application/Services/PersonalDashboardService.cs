using Application.Common;
using Application.Interface;
using Application.Repository;
using Application.Response;
using Application.Response.Dashboard;
using Domain.Enums;

namespace Application.Services
{
    public class PersonalDashboardService : IPersonalDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;

        public PersonalDashboardService(IUnitOfWork unitOfWork, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetOverviewAsync(Guid? periodId)
        {
            var response = new ApiResponse();
            var claim = GetClaim(response);
            if (claim == null)
            {
                return response;
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == claim.Id);
            if (user == null || !user.OrganizationId.HasValue)
            {
                return response.SetBadRequest(message: "User organization not found");
            }

            var period = await ResolvePeriodAsync(periodId, user.OrganizationId.Value);
            if (periodId.HasValue && period == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            if (period == null)
            {
                return response.SetOk(new PersonalDashboardOverviewResponse());
            }

            var today = DateOnly.FromDateTime(VietnamTime.Now);
            var counts = await _unitOfWork.WorkTasks.GetPersonalTaskCountsAsync(
                claim.Id, period.Id, today, today.AddDays(3));

            return response.SetOk(new PersonalDashboardOverviewResponse
            {
                PeriodId = period.Id,
                PeriodName = period.Name,
                TotalTasks = counts.TotalTasks,
                NewTasks = counts.NewTasks,
                InProgressTasks = counts.InProgressTasks,
                WaitingEvaluationTasks = counts.WaitingEvaluationTasks,
                RevisionRequiredTasks = counts.RevisionRequiredTasks,
                CompletedTasks = counts.CompletedTasks,
                CancelledTasks = counts.CancelledTasks,
                OverdueTasks = counts.OverdueTasks,
                DueSoonTasks = counts.DueSoonTasks
            });
        }

        public async Task<ApiResponse> GetAttentionTasksAsync(Guid? periodId, int? limit)
        {
            var response = new ApiResponse();
            var claim = GetClaim(response);
            if (claim == null)
            {
                return response;
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(x => x.Id == claim.Id);
            if (user == null || !user.OrganizationId.HasValue)
            {
                return response.SetBadRequest(message: "User organization not found");
            }

            var period = await ResolvePeriodAsync(periodId, user.OrganizationId.Value);
            if (periodId.HasValue && period == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            if (period == null)
            {
                return response.SetOk(Array.Empty<PersonalAttentionTaskResponse>());
            }

            var take = Math.Clamp(limit ?? 5, 1, 20);
            var today = DateOnly.FromDateTime(VietnamTime.Now);
            var tasks = await _unitOfWork.WorkTasks.GetPersonalAttentionTasksAsync(
                claim.Id, period.Id, today, today.AddDays(3), take);

            return response.SetOk(tasks);
        }

        private async Task<Domain.Entity.EvaluationPeriod?> ResolvePeriodAsync(Guid? periodId, Guid organizationId)
        {
            if (periodId.HasValue)
            {
                return await _unitOfWork.EvaluationPeriods.GetAsync(
                    x => x.Id == periodId.Value && x.OrganizationId == organizationId);
            }

            var periods = await _unitOfWork.EvaluationPeriods.GetAllAsync(
                x => x.OrganizationId == organizationId
                    && (x.Status == PeriodStatus.ACTIVE || x.Status == PeriodStatus.EVALUATING));

            return periods
                .OrderByDescending(x => x.Status == PeriodStatus.EVALUATING)
                .ThenByDescending(x => x.StartDate)
                .FirstOrDefault();
        }

        private ClaimDTO? GetClaim(ApiResponse response)
        {
            try
            {
                return _claimService.GetUserClaim();
            }
            catch
            {
                response.SetBadRequest(message: "User claim not found");
                return null;
            }
        }
    }
}

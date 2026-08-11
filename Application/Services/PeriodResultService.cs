using Application.Common;
using Application.Interface;
using Application.Request.PeriodResult;
using Application.Response;
using Application.Response.PeriodResult;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class PeriodResultService : IPeriodResultService
    {
        private const decimal CommonMaxScore = 30;
        private const decimal TaskMaxScore = 70;
        private const decimal TotalMaxScore = 100;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;

        public PeriodResultService(IUnitOfWork unitOfWork, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetMyResultAsync(Guid periodId)
        {
            var response = new ApiResponse();
            var context = await GetContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var period = context.Period!;
            var user = context.User!;
            var result = period.Status == PeriodStatus.LOCKED
                ? await _unitOfWork.EmployeePeriodResults.GetByPeriodUserAsync(period.Id, user.Id)
                    ?? new EmployeePeriodResult
                    {
                        PeriodId = period.Id,
                        UserId = user.Id,
                        Status = EmployeeEvaluationStatus.LOCKED
                    }
                : await GetOrCreateDraftResultAsync(period, user.Id);
            var scores = await CalculateScoresAsync(period.Id, user.Id);

            if (period.Status != PeriodStatus.LOCKED && result.Status == EmployeeEvaluationStatus.DRAFT)
            {
                result.CommonScore = scores.CommonScore;
                result.TaskScore = scores.TaskScore;
                result.TotalScore = scores.TotalScore;
                result.ModifiedDate = VietnamTime.Now;
                result.ModifiedBy = user.Id;
                await _unitOfWork.SaveChangeAsync();
            }

            return response.SetOk(ToResponse(result, period));
        }

        public async Task<ApiResponse> UpdateSelfProposalAsync(Guid periodId, UpdateSelfProposalRequest request)
        {
            var response = new ApiResponse();
            var context = await GetContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var period = context.Period!;
            var user = context.User!;
            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (!request.SelfProposedRating.HasValue)
            {
                return response.SetBadRequest(message: "Self proposed rating is required");
            }

            var result = await GetOrCreateDraftResultAsync(period, user.Id);
            if (result.Status != EmployeeEvaluationStatus.DRAFT)
            {
                return response.SetBadRequest(message: "Self proposal can only be updated while result is draft");
            }

            result.SelfProposedRating = request.SelfProposedRating.Value;
            result.ModifiedDate = VietnamTime.Now;
            result.ModifiedBy = user.Id;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update self proposal successfully");
        }

        public async Task<ApiResponse> SubmitAsync(Guid periodId)
        {
            var response = new ApiResponse();
            var context = await GetContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var period = context.Period!;
            var user = context.User!;
            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (!CanSubmitInPeriod(period.Status))
            {
                return response.SetBadRequest(message: "Period result can only be submitted in ACTIVE or EVALUATING periods");
            }

            var result = await GetOrCreateDraftResultAsync(period, user.Id);
            if (result.Status != EmployeeEvaluationStatus.DRAFT)
            {
                return response.SetBadRequest(message: "Only draft period results can be submitted");
            }

            if (!result.SelfProposedRating.HasValue)
            {
                return response.SetBadRequest(message: "Self proposed rating is required before submit");
            }

            var hasSelfEvaluation = await _unitOfWork.EmployeeCriterionScores.GetAsync(
                x => x.PeriodId == periodId && x.UserId == user.Id);
            if (hasSelfEvaluation == null)
            {
                return response.SetBadRequest(message: "Self evaluation data is required before submit");
            }

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var scores = await CalculateScoresAsync(periodId, user.Id);
                var now = VietnamTime.Now;

                result.CommonScore = scores.CommonScore;
                result.TaskScore = scores.TaskScore;
                result.TotalScore = scores.TotalScore;
                result.Status = EmployeeEvaluationStatus.SUBMITTED;
                result.SubmittedAt = now;
                result.ModifiedDate = now;
                result.ModifiedBy = user.Id;

                await _unitOfWork.SaveChangeAsync();
            });

            return response.SetOk("Submit period result successfully");
        }

        public async Task<ApiResponse> GetSummaryAsync(
            Guid periodId,
            PeriodEvaluationSummaryQueryRequest request)
        {
            var response = new ApiResponse();
            var accessResponse = await ValidateSummaryAccessAsync(periodId);
            if (accessResponse.ErrorResponse != null)
            {
                return accessResponse.ErrorResponse;
            }

            var period = accessResponse.Period!;
            var results = await _unitOfWork.EmployeePeriodResults.GetAllAsync(
                x => x.PeriodId == periodId,
                query => query.Include(x => x.User),
                pageIndex: 1,
                pageSize: int.MaxValue);

            var filteredResults = results
                .Where(x => !request.Status.HasValue || x.Status == request.Status.Value)
                .Where(x => !request.Rating.HasValue
                    || x.SelfProposedRating == request.Rating.Value
                    || x.ManagerProposedRating == request.Rating.Value)
                .Where(x => string.IsNullOrWhiteSpace(request.Search)
                    || (x.User.FullName?.Contains(request.Search.Trim(), StringComparison.OrdinalIgnoreCase) ?? false))
                .OrderBy(x => x.User.FullName)
                .ThenBy(x => x.UserId)
                .ToList();

            var items = filteredResults
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(ToSummaryItemResponse)
                .ToList();

            return response.SetOk(new PeriodEvaluationSummaryResponse
            {
                PeriodId = period.Id,
                PeriodName = period.Name,
                PeriodStatus = period.Status,
                TotalEmployees = filteredResults.Count,
                Results = items
            });
        }

        private async Task<PeriodResultSummaryAccess> ValidateSummaryAccessAsync(Guid periodId)
        {
            var access = new PeriodResultSummaryAccess();
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Unauthorized,
                    false,
                    "User claim not found");
                return access;
            }

            var manager = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (manager == null)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Current user was not found");
                return access;
            }

            var roleCode = manager.Role?.Code;
            var canViewSummary = string.Equals(roleCode, "ADMIN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, "PP", StringComparison.OrdinalIgnoreCase);
            if (!canViewSummary)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Only ADMIN, TP or PP can view period evaluation summary");
                return access;
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId);
            if (period == null)
            {
                access.ErrorResponse = response.SetNotFound(message: "Evaluation period not found");
                return access;
            }

            if (!string.Equals(roleCode, "ADMIN", StringComparison.OrdinalIgnoreCase)
                && manager.OrganizationId != period.OrganizationId)
            {
                access.ErrorResponse = response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "You can only view period results in your organization");
                return access;
            }

            access.Period = period;
            return access;
        }

        private static PeriodEvaluationSummaryItemResponse ToSummaryItemResponse(EmployeePeriodResult result)
        {
            return new PeriodEvaluationSummaryItemResponse
            {
                UserId = result.UserId,
                FullName = result.User.FullName,
                CommonScore = result.CommonScore,
                TaskScore = result.TaskScore,
                TotalScore = result.TotalScore,
                SelfProposedRating = result.SelfProposedRating,
                ManagerScore = result.ManagerScore,
                ManagerProposedRating = result.ManagerProposedRating,
                KeyTaskAssessment = result.KeyTaskAssessment,
                Status = result.Status
            };
        }

        private async Task<PeriodResultContext> GetContextAsync(Guid periodId)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return new PeriodResultContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Unauthorized, false, "User claim not found")
                };
            }

            var user = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (user == null)
            {
                return new PeriodResultContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user was not found")
                };
            }

            if (!user.OrganizationId.HasValue)
            {
                return new PeriodResultContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user organization was not found")
                };
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId);
            if (period == null)
            {
                return new PeriodResultContext
                {
                    ErrorResponse = response.SetNotFound(message: "Evaluation period not found")
                };
            }

            if (period.OrganizationId != user.OrganizationId.Value)
            {
                return new PeriodResultContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "You cannot access period result from another organization")
                };
            }

            return new PeriodResultContext
            {
                Period = period,
                User = user
            };
        }

        private async Task<EmployeePeriodResult> GetOrCreateDraftResultAsync(EvaluationPeriod period, Guid userId)
        {
            var result = await _unitOfWork.EmployeePeriodResults.GetByPeriodUserAsync(period.Id, userId);
            if (result != null)
            {
                return result;
            }

            result = new EmployeePeriodResult
            {
                PeriodId = period.Id,
                UserId = userId,
                CommonScore = 0,
                TaskScore = 0,
                TotalScore = 0,
                Status = EmployeeEvaluationStatus.DRAFT,
                CreatedBy = userId
            };

            await _unitOfWork.EmployeePeriodResults.AddAsync(result);
            return result;
        }

        private async Task<CalculatedScores> CalculateScoresAsync(Guid periodId, Guid userId)
        {
            var criterionScores = await _unitOfWork.EmployeeCriterionScores.GetByPeriodUserAsync(periodId, userId);
            var commonScore = criterionScores
                .Where(x => x.Criterion.CriterionType == CriterionType.ITEM)
                .Sum(x => x.SelfScore);
            commonScore = decimal.Min(commonScore, CommonMaxScore);

            var tasks = await _unitOfWork.WorkTasks.GetAllAsync(
                x => x.PeriodId == periodId && x.AssigneeId == userId,
                query => query.Include(x => x.Evaluations),
                pageIndex: 1,
                pageSize: int.MaxValue);

            var validTasks = tasks
                .Select(task => new
                {
                    Task = task,
                    Evaluation = task.Evaluations
                        .Where(evaluation => evaluation.IsFinal && evaluation.Decision == EvaluationDecision.APPROVED)
                        .OrderByDescending(evaluation => evaluation.EvaluationRound)
                        .FirstOrDefault()
                })
                .Where(x => x.Evaluation != null)
                .ToList();

            var maxConvertedScore = validTasks.Sum(x => x.Task.BaseScore * x.Task.DifficultyPercent / 100m);
            var convertedScore = validTasks.Sum(x => x.Evaluation!.ConvertedScore);
            var taskScore = maxConvertedScore <= 0
                ? 0
                : convertedScore / maxConvertedScore * TaskMaxScore;
            taskScore = decimal.Min(taskScore, TaskMaxScore);

            var totalScore = decimal.Min(commonScore + taskScore, TotalMaxScore);

            return new CalculatedScores
            {
                CommonScore = decimal.Round(commonScore, 6),
                TaskScore = decimal.Round(taskScore, 6),
                TotalScore = decimal.Round(totalScore, 6)
            };
        }

        private static PeriodResultResponse ToResponse(EmployeePeriodResult result, EvaluationPeriod period)
        {
            return new PeriodResultResponse
            {
                PeriodId = period.Id,
                PeriodName = period.Name,
                CommonScore = result.CommonScore,
                CommonMaxScore = CommonMaxScore,
                TaskScore = result.TaskScore,
                TaskMaxScore = TaskMaxScore,
                TotalScore = result.TotalScore,
                TotalMaxScore = TotalMaxScore,
                SelfProposedRating = result.SelfProposedRating,
                Status = result.Status,
                SubmittedAt = result.SubmittedAt
            };
        }

        private static bool CanSubmitInPeriod(PeriodStatus status)
        {
            return status == PeriodStatus.ACTIVE || status == PeriodStatus.EVALUATING;
        }

        private class PeriodResultContext
        {
            public EvaluationPeriod? Period { get; set; }
            public UserAccount? User { get; set; }
            public ApiResponse? ErrorResponse { get; set; }
        }

        private class PeriodResultSummaryAccess
        {
            public EvaluationPeriod? Period { get; set; }
            public ApiResponse? ErrorResponse { get; set; }
        }

        private class CalculatedScores
        {
            public decimal CommonScore { get; set; }
            public decimal TaskScore { get; set; }
            public decimal TotalScore { get; set; }
        }
    }
}

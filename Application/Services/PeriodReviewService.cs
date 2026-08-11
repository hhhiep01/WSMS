using Application.Common;
using Application.Interface;
using Application.Request.PeriodReview;
using Application.Response;
using Application.Response.PeriodReview;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class PeriodReviewService : IPeriodReviewService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;

        public PeriodReviewService(IUnitOfWork unitOfWork, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetEmployeesAsync(Guid periodId)
        {
            var response = new ApiResponse();
            var context = await GetReviewContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var manager = context.Manager!;
            var period = context.Period!;
            var results = await _unitOfWork.EmployeePeriodResults.GetAllAsync(
                x => x.PeriodId == period.Id && x.Status == EmployeeEvaluationStatus.SUBMITTED,
                query => query.Include(x => x.User),
                pageIndex: 1,
                pageSize: int.MaxValue);

            var items = results
                .Where(x => x.User.OrganizationId == manager.OrganizationId)
                .OrderBy(x => x.User.FullName)
                .Select(x => new PeriodReviewEmployeeResponse
                {
                    UserId = x.UserId,
                    FullName = x.User.FullName,
                    CommonScore = x.CommonScore,
                    TaskScore = x.TaskScore,
                    TotalScore = x.TotalScore,
                    SelfProposedRating = x.SelfProposedRating,
                    SubmittedAt = x.SubmittedAt,
                    Status = x.Status
                })
                .ToList();

            return response.SetOk(items);
        }

        public async Task<ApiResponse> GetEmployeeDetailAsync(Guid periodId, Guid userId)
        {
            var response = new ApiResponse();
            var context = await GetEmployeeReviewContextAsync(periodId, userId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var result = context.Result!;
            if (result.Status != EmployeeEvaluationStatus.SUBMITTED
                && result.Status != EmployeeEvaluationStatus.REVIEWED)
            {
                return response.SetBadRequest(message: "Only submitted or reviewed period results can be viewed for review");
            }

            var criteria = await GetCriterionResponsesAsync(context.Period!.OrganizationId, periodId, userId);
            var tasks = await GetTaskResponsesAsync(periodId, userId);

            return response.SetOk(new PeriodReviewDetailResponse
            {
                PeriodId = context.Period.Id,
                PeriodName = context.Period.Name,
                Employee = new PeriodReviewEmployeeInfoResponse
                {
                    Id = context.Employee!.Id,
                    FullName = context.Employee.FullName,
                    Email = context.Employee.Email
                },
                CommonScore = result.CommonScore,
                TaskScore = result.TaskScore,
                TotalScore = result.TotalScore,
                SelfProposedRating = result.SelfProposedRating,
                SubmittedAt = result.SubmittedAt,
                Status = result.Status,
                ManagerScore = result.ManagerScore,
                ManagerProposedRating = result.ManagerProposedRating,
                KeyTaskAssessment = result.KeyTaskAssessment,
                ReviewedBy = result.ReviewedBy,
                ReviewerName = result.Reviewer?.FullName,
                ReviewedAt = result.ReviewedAt,
                Criteria = criteria,
                Tasks = tasks
            });
        }

        public async Task<ApiResponse> ReviewAsync(Guid periodId, Guid userId, ReviewPeriodResultRequest request)
        {
            var response = new ApiResponse();
            var context = await GetEmployeeReviewContextAsync(periodId, userId);
            if (context.ErrorResponse != null)
            {
                return context.ErrorResponse;
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(context.Period!);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (!CanReviewInPeriod(context.Period!.Status))
            {
                return response.SetBadRequest(message: "Period review is only allowed in ACTIVE or EVALUATING periods");
            }

            var result = context.Result!;
            if (result.Status != EmployeeEvaluationStatus.SUBMITTED)
            {
                return response.SetBadRequest(message: "Only submitted period results can be reviewed");
            }

            var now = VietnamTime.Now;
            result.ManagerScore = decimal.Round(request.ManagerScore.Value, 6);
            result.ManagerProposedRating = request.ManagerProposedRating.Value;
            result.KeyTaskAssessment = string.IsNullOrWhiteSpace(request.KeyTaskAssessment)
                ? null
                : request.KeyTaskAssessment.Trim();
            result.ReviewedBy = context.Manager!.Id;
            result.ReviewedAt = now;
            result.Status = EmployeeEvaluationStatus.REVIEWED;
            result.ModifiedBy = context.Manager.Id;
            result.ModifiedDate = now;

            await _unitOfWork.SaveChangeAsync();
            return response.SetOk("Review period result successfully");
        }

        private async Task<PeriodReviewContext> GetEmployeeReviewContextAsync(Guid periodId, Guid userId)
        {
            var context = await GetReviewContextAsync(periodId);
            if (context.ErrorResponse != null)
            {
                return context;
            }

            var employee = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == userId,
                query => query.Include(x => x.Organization));
            if (employee == null)
            {
                context.ErrorResponse = new ApiResponse().SetNotFound(message: "Employee not found");
                return context;
            }

            if (employee.OrganizationId != context.Manager!.OrganizationId
                || employee.OrganizationId != context.Period!.OrganizationId)
            {
                context.ErrorResponse = new ApiResponse().SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "You cannot review an employee from another organization");
                return context;
            }

            var result = await _unitOfWork.EmployeePeriodResults.GetAsync(
                x => x.PeriodId == periodId && x.UserId == userId,
                query => query
                    .Include(x => x.User)
                    .Include(x => x.Reviewer));
            if (result == null)
            {
                context.ErrorResponse = new ApiResponse().SetNotFound(message: "Employee period result not found");
                return context;
            }

            context.Employee = employee;
            context.Result = result;
            return context;
        }

        private async Task<PeriodReviewContext> GetReviewContextAsync(Guid periodId)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Unauthorized, false, "User claim not found")
                };
            }

            var manager = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (manager == null)
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Current user was not found")
                };
            }

            if (!IsReviewer(manager.Role?.Code))
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Only TP or PP can review period results")
                };
            }

            if (!manager.OrganizationId.HasValue)
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "Manager organization was not found")
                };
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId);
            if (period == null)
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetNotFound(message: "Evaluation period not found")
                };
            }

            if (period.OrganizationId != manager.OrganizationId.Value)
            {
                return new PeriodReviewContext
                {
                    ErrorResponse = response.SetApiResponse(HttpStatusCode.Forbidden, false, "You cannot review a period from another organization")
                };
            }

            return new PeriodReviewContext
            {
                Manager = manager,
                Period = period
            };
        }

        private async Task<List<PeriodReviewCriterionResponse>> GetCriterionResponsesAsync(
            Guid organizationId,
            Guid periodId,
            Guid userId)
        {
            var criteria = await _unitOfWork.CommonCriteria.GetAllAsync(
                x => x.OrganizationId == organizationId && x.IsActive,
                pageIndex: 1,
                pageSize: int.MaxValue);
            var scores = await _unitOfWork.EmployeeCriterionScores.GetByPeriodUserAsync(periodId, userId);
            var scoreByCriterionId = scores.ToDictionary(x => x.CriterionId);

            return BuildCriterionTree(criteria, scoreByCriterionId);
        }

        private async Task<List<PeriodReviewTaskResponse>> GetTaskResponsesAsync(Guid periodId, Guid userId)
        {
            var tasks = await _unitOfWork.WorkTasks.GetAllAsync(
                x => x.PeriodId == periodId && x.AssigneeId == userId,
                query => query.Include(x => x.Evaluations)
                    .ThenInclude(x => x.Evaluator),
                pageIndex: 1,
                pageSize: int.MaxValue);

            return tasks
                .OrderBy(x => x.AssignedDate)
                .ThenBy(x => x.Title)
                .Select(ToTaskResponse)
                .ToList();
        }

        private static List<PeriodReviewCriterionResponse> BuildCriterionTree(
            List<CommonCriterion> criteria,
            Dictionary<Guid, EmployeeCriterionScore> scoreByCriterionId)
        {
            var orderedCriteria = criteria
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .ThenBy(x => x.Id)
                .ToList();
            var responseById = orderedCriteria.ToDictionary(
                x => x.Id,
                x => ToCriterionResponse(x, scoreByCriterionId));
            var roots = new List<PeriodReviewCriterionResponse>();

            foreach (var criterion in orderedCriteria)
            {
                var item = responseById[criterion.Id];
                if (criterion.ParentId.HasValue && responseById.TryGetValue(criterion.ParentId.Value, out var parent))
                {
                    parent.Children.Add(item);
                }
                else
                {
                    roots.Add(item);
                }
            }

            return roots;
        }

        private static PeriodReviewCriterionResponse ToCriterionResponse(
            CommonCriterion criterion,
            Dictionary<Guid, EmployeeCriterionScore> scoreByCriterionId)
        {
            scoreByCriterionId.TryGetValue(criterion.Id, out var score);

            return new PeriodReviewCriterionResponse
            {
                Id = criterion.Id,
                Code = criterion.Code,
                Content = criterion.Content,
                CriterionType = criterion.CriterionType,
                MaxScore = criterion.MaxScore,
                SortOrder = criterion.SortOrder,
                IsMet = criterion.CriterionType == CriterionType.ITEM ? score?.IsMet : null,
                SelfScore = criterion.CriterionType == CriterionType.ITEM ? score?.SelfScore ?? 0 : null,
                SelfNote = criterion.CriterionType == CriterionType.ITEM ? score?.SelfNote : null
            };
        }

        private static PeriodReviewTaskResponse ToTaskResponse(WorkTask task)
        {
            var finalEvaluation = task.Evaluations
                .Where(x => x.IsFinal && x.Decision == EvaluationDecision.APPROVED)
                .OrderByDescending(x => x.EvaluationRound)
                .FirstOrDefault();

            return new PeriodReviewTaskResponse
            {
                Id = task.Id,
                Title = task.Title,
                WorkType = task.WorkType,
                AssignedDate = task.AssignedDate,
                DueDate = task.DueDate,
                CompletedDate = task.CompletedDate,
                BaseScore = task.BaseScore,
                DifficultyPercent = task.DifficultyPercent,
                MaxConvertedScore = decimal.Round(task.BaseScore * task.DifficultyPercent / 100m, 6),
                ProgressPercent = task.ProgressPercent,
                ResultDescription = task.ResultDescription,
                Status = task.Status,
                FinalEvaluation = finalEvaluation == null ? null : new PeriodReviewTaskEvaluationResponse
                {
                    Id = finalEvaluation.Id,
                    EvaluatorId = finalEvaluation.EvaluatorId,
                    EvaluatorName = finalEvaluation.Evaluator?.FullName,
                    EvaluationRound = finalEvaluation.EvaluationRound,
                    ProgressPercent = finalEvaluation.ProgressPercent,
                    QualityPercent = finalEvaluation.QualityPercent,
                    ActualScore = finalEvaluation.ActualScore,
                    ConvertedScore = finalEvaluation.ConvertedScore,
                    Decision = finalEvaluation.Decision,
                    Comment = finalEvaluation.Comment,
                    EvaluatedAt = finalEvaluation.EvaluatedAt
                }
            };
        }

        private static bool IsReviewer(string? role)
        {
            return string.Equals(role, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "PP", StringComparison.OrdinalIgnoreCase);
        }

        private static bool CanReviewInPeriod(PeriodStatus status)
        {
            return status == PeriodStatus.ACTIVE || status == PeriodStatus.EVALUATING;
        }

        private class PeriodReviewContext
        {
            public UserAccount? Manager { get; set; }
            public EvaluationPeriod? Period { get; set; }
            public UserAccount? Employee { get; set; }
            public EmployeePeriodResult? Result { get; set; }
            public ApiResponse? ErrorResponse { get; set; }
        }
    }
}

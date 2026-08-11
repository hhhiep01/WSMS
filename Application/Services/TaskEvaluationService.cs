using Application.Common;
using Application.Interface;
using Application.Policies;
using Application.Request.Task;
using Application.Request.TaskEvaluation;
using Application.Response;
using Application.Response.Task;
using Application.Response.TaskEvaluation;
using AutoMapper;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Services
{
    public class TaskEvaluationService : ITaskEvaluationService
    {
        private const string EvaluationRoundConstraint = "UX_TaskEvaluations_task_id_evaluation_round";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IClaimService _claimService;
        private readonly IMapper _mapper;

        public TaskEvaluationService(
            IUnitOfWork unitOfWork,
            IClaimService claimService,
            IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _claimService = claimService;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetWaitingEvaluationAsync(TaskQueryRequest request)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var manager = await GetCurrentUserWithRoleAsync(claim.Id);
            if (manager == null)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Current user was not found");
            }

            if (!TaskEvaluationPolicy.IsManager(manager))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Only TP or PP can evaluate tasks");
            }

            if (!manager.OrganizationId.HasValue)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Manager organization was not found");
            }

            var (tasks, totalCount) = await _unitOfWork.WorkTasks.GetPagedAsync(
                request,
                forcedOrganizationId: manager!.OrganizationId,
                forcedStatus: WorkTaskStatus.WAITING_EVALUATION);
            var items = _mapper.Map<IEnumerable<TaskResponse>>(tasks);

            return response.SetOk(new PagedResult<TaskResponse>(
                items,
                totalCount,
                request.PageNumber,
                request.PageSize));
        }

        public async Task<ApiResponse> EvaluateAsync(Guid taskId, EvaluateTaskRequest request)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var manager = await GetCurrentUserWithRoleAsync(claim.Id);
            if (manager == null)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Current user was not found");
            }

            if (!TaskEvaluationPolicy.IsManager(manager))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Only TP or PP can evaluate tasks");
            }

            if (!manager.OrganizationId.HasValue)
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "Manager organization was not found");
            }

            var task = await GetTaskWithPeriodAsync(taskId);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            if (!TaskEvaluationPolicy.IsSameOrganization(manager, task))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "You cannot evaluate a task from another organization");
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (task.Status != WorkTaskStatus.WAITING_EVALUATION)
            {
                return response.SetBadRequest(
                    message: "Only tasks waiting for evaluation can be evaluated");
            }

            if (!TaskEvaluationPolicy.CanEvaluateInPeriod(task.Period.Status))
            {
                return response.SetBadRequest(
                    message: "Tasks can only be evaluated in ACTIVE or EVALUATING periods");
            }

            var actualScore = task.BaseScore *
                (0.3m * request.ProgressPercent / 100m
                    + 0.7m * request.QualityPercent / 100m);
            var convertedScore = actualScore * task.DifficultyPercent / 100m;
            var decision = request.Decision!.Value;
            var now = VietnamTime.Now;
            var evaluationRound = 0;
            try
            {
                await _unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    var claimed = await _unitOfWork.WorkTasks.TryClaimForEvaluationAsync(
                        task.Id,
                        manager.Id,
                        now);
                    if (!claimed)
                    {
                        throw new EvaluationClaimException();
                    }

                    evaluationRound = await _unitOfWork.TaskEvaluations.GetLastRoundAsync(task.Id) + 1;
                    var evaluation = new Domain.Entity.TaskEvaluation
                    {
                        Id = Guid.NewGuid(),
                        TaskId = task.Id,
                        EvaluatorId = manager.Id,
                        EvaluationRound = evaluationRound,
                        ProgressPercent = request.ProgressPercent,
                        QualityPercent = request.QualityPercent,
                        ActualScore = decimal.Round(actualScore, 6),
                        ConvertedScore = decimal.Round(convertedScore, 6),
                        Decision = decision,
                        Comment = string.IsNullOrWhiteSpace(request.Comment)
                            ? null
                            : request.Comment.Trim(),
                        IsFinal = decision == EvaluationDecision.APPROVED,
                        EvaluatedAt = now,
                        CreatedBy = manager.Id
                    };

                    task.Status = decision == EvaluationDecision.APPROVED
                        ? WorkTaskStatus.COMPLETED
                        : WorkTaskStatus.REVISION_REQUIRED;
                    task.CompletedDate = decision == EvaluationDecision.APPROVED
                        ? DateOnly.FromDateTime(now)
                        : task.CompletedDate;
                    task.ModifiedDate = now;
                    task.ModifiedBy = manager.Id;

                    await _unitOfWork.TaskEvaluations.AddAsync(evaluation);
                    await _unitOfWork.SaveChangeAsync();
                });
            }
            catch (EvaluationClaimException)
            {
                return response.SetBadRequest(
                    message: "Only tasks waiting for evaluation can be evaluated. The task may have been evaluated by another request.");
            }
            catch (DbUpdateException exception) when (IsEvaluationRoundConflict(exception))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Conflict,
                    false,
                    "This task was evaluated concurrently. Refresh and try again");
            }

            return response.SetOk("Evaluate task successfully");
        }

        public async Task<ApiResponse> GetHistoryAsync(Guid taskId)
        {
            var response = new ApiResponse();
            var claimResponse = TryGetClaim(out var claim);
            if (claimResponse != null)
            {
                return claimResponse;
            }

            var task = await GetTaskWithPeriodAsync(taskId);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var currentUser = await GetCurrentUserWithRoleAsync(claim.Id);
            if (!TaskEvaluationPolicy.CanViewHistory(task, currentUser, claim.Id))
            {
                return response.SetApiResponse(
                    HttpStatusCode.Forbidden,
                    false,
                    "You don't have permission to view task evaluations");
            }

            var evaluations = await _unitOfWork.TaskEvaluations.GetHistoryAsync(taskId);
            return response.SetOk(evaluations.Select(TaskEvaluationResponse.FromEntity));
        }

        private ApiResponse? TryGetClaim(out ClaimDTO claim)
        {
            try
            {
                claim = _claimService.GetUserClaim();
                return null;
            }
            catch
            {
                claim = new ClaimDTO();
                return new ApiResponse().SetApiResponse(
                    HttpStatusCode.Unauthorized,
                    false,
                    "User claim not found");
            }
        }

        private Task<UserAccount?> GetCurrentUserWithRoleAsync(Guid userId)
        {
            return _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == userId,
                query => query.Include(x => x.Role));
        }

        private Task<WorkTask?> GetTaskWithPeriodAsync(Guid taskId)
        {
            return _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == taskId,
                query => query.Include(x => x.Period));
        }

        private static bool IsEvaluationRoundConflict(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                if (current.Message.Contains(
                    EvaluationRoundConstraint,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class EvaluationClaimException : Exception
        {
        }
    }
}

using Application.Common;
using Application.Interface;
using Application.Policies;
using Application.Request.Task;
using Application.Response;
using Application.Response.Task;
using AutoMapper;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Services
{
    public class TaskService : ITaskService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IClaimService _claimService;

        public TaskService(IUnitOfWork unitOfWork, IMapper mapper, IClaimService claimService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _claimService = claimService;
        }

        public async Task<ApiResponse> GetAllAsync(TaskQueryRequest request)
        {
            var response = new ApiResponse();
            var (tasks, totalCount) = await _unitOfWork.WorkTasks.GetPagedAsync(request);
            var items = _mapper.Map<IEnumerable<TaskResponse>>(tasks);

            return response.SetOk(new PagedResult<TaskResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetMyTasksAsync(TaskQueryRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "User claim not found");
            }

            var (tasks, totalCount) = await _unitOfWork.WorkTasks.GetPagedAsync(request, claim.Id);
            var items = _mapper.Map<IEnumerable<TaskResponse>>(tasks);

            return response.SetOk(new PagedResult<TaskResponse>(
                items, totalCount, request.PageNumber, request.PageSize));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                IncludeTaskDetails);

            return task == null
                ? response.SetNotFound(message: "Task not found")
                : response.SetOk(_mapper.Map<TaskResponse>(task));
        }

        public async Task<ApiResponse> CreateAsync(CreateTaskRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "User claim not found");
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == request.PeriodId);
            if (period == null)
            {
                return response.SetNotFound(message: "Evaluation period not found");
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (period.Status != PeriodStatus.ACTIVE)
            {
                return response.SetBadRequest(message: "Only active evaluation periods can create tasks");
            }

            var assigner = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == claim.Id,
                query => query.Include(x => x.Role));
            if (assigner == null)
            {
                return response.SetBadRequest(message: "Assigner not found");
            }

            if (!TaskPolicy.CanCreateTask(assigner.Role?.Code))
            {
                return response.SetBadRequest(message: "You don't have permission to create task");
            }

            if (assigner.OrganizationId != period.OrganizationId)
            {
                return response.SetBadRequest(message: "Assigner does not belong to this evaluation period organization");
            }

            var template = await _unitOfWork.WorkTemplates.GetAsync(
                x => x.Id == request.WorkTemplateId,
                query => query.Include(x => x.WorkCategory));
            if (template == null)
            {
                return response.SetBadRequest(message: "Work template not found");
            }

            if (!template.IsActive)
            {
                return response.SetBadRequest(message: "Work template is inactive");
            }

            if (template.WorkCategory == null)
            {
                return response.SetBadRequest(message: "Work template category not found");
            }

            if (template.WorkCategory.OrganizationId != period.OrganizationId)
            {
                return response.SetBadRequest(message: "Work template does not belong to this evaluation period organization");
            }

            var assignee = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == request.AssigneeId,
                query => query.Include(x => x.Role));
            if (assignee == null)
            {
                return response.SetBadRequest(message: "Assignee not found");
            }

            if (string.Equals(assignee.Role?.Code, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                return response.SetBadRequest(message: "Cannot assign task to ADMIN");
            }

            if (assignee.OrganizationId != period.OrganizationId)
            {
                return response.SetBadRequest(message: "Assignee does not belong to this evaluation period organization");
            }

            if (!TaskPolicy.IsAssignedDateWithinPeriod(request.AssignedDate, period))
            {
                return response.SetBadRequest(
                    message: "Assigned date must be within the evaluation period");
            }

            if (!TaskPolicy.IsDueDateWithinPeriod(request.DueDate, period))
            {
                return response.SetBadRequest(
                    message: "Due date must not exceed the evaluation period");
            }

            if (template.BaseScore < 0)
            {
                return response.SetBadRequest(
                    message: "Work template base score must be greater than or equal to 0");
            }

            if (template.DifficultyPercent < 0)
            {
                return response.SetBadRequest(
                    message: "Work template difficulty percent must be greater than or equal to 0");
            }

            var task = new WorkTask
            {
                PeriodId = request.PeriodId,
                WorkTemplateId = template.Id,
                AssignedBy = claim.Id,
                AssigneeId = request.AssigneeId,
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                ExpectedOutput = template.ExpectedOutput,
                WorkType = template.WorkType,
                AssignedDate = request.AssignedDate,
                DueDate = request.DueDate,
                CompletedDate = null,
                BaseScore = template.BaseScore,
                DifficultyPercent = template.DifficultyPercent,
                ProgressPercent = 0,
                ResultDescription = null,
                Status = WorkTaskStatus.NEW
            };

            await _unitOfWork.WorkTasks.AddAsync(task);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create task successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateTaskRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "User claim not found");
            }

            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Period));
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var taskLockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (taskLockResponse != null)
            {
                return taskLockResponse;
            }

            var period = await _unitOfWork.EvaluationPeriods.GetAsync(
                x => x.Id == request.PeriodId);
            if (period == null)
            {
                return response.SetBadRequest(message: "Period not found");
            }

            var requestedPeriodLockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(period);
            if (requestedPeriodLockResponse != null)
            {
                return requestedPeriodLockResponse;
            }

            if (request.WorkTemplateId.HasValue)
            {
                var template = await _unitOfWork.WorkTemplates.GetAsync(
                    x => x.Id == request.WorkTemplateId.Value);
                if (template == null)
                {
                    return response.SetBadRequest(message: "Work template not found");
                }
            }

            var assignee = await _unitOfWork.UserAccounts.GetAsync(
                x => x.Id == request.AssigneeId);
            if (assignee == null)
            {
                return response.SetBadRequest(message: "Assignee not found");
            }

            var requestedStatus = Enum.Parse<WorkTaskStatus>(request.Status.Trim(), true);
            if (!TaskPolicy.CanUpdateWorkflowFields(
                task,
                requestedStatus,
                request.CompletedDate))
            {
                return response.SetBadRequest(
                    message: "Task status and completed date must be changed through task workflow endpoints");
            }

            _mapper.Map(request, task);
            task.AssignedBy = claim.Id;
            task.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update task successfully");
        }

        public async Task<ApiResponse> UpdateResultAsync(Guid id, UpdateTaskResultRequest request)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "User claim not found");
            }

            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Period));
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var taskLockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (taskLockResponse != null)
            {
                return taskLockResponse;
            }

            if (task.AssigneeId != claim.Id)
            {
                return response.SetBadRequest(message: "Only assignee can update this task result");
            }

            if (task.Status != WorkTaskStatus.IN_PROGRESS
                && task.Status != WorkTaskStatus.REVISION_REQUIRED)
            {
                return response.SetBadRequest(message: "Only IN_PROGRESS or REVISION_REQUIRED task can update result");
            }

            task.ProgressPercent = request.ProgressPercent;
            task.ResultDescription = request.ResultDescription?.Trim();
            task.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update task result successfully");
        }

        public async Task<ApiResponse> StartAsync(Guid id)
        {
            return await ChangeStatusAsync(
                id,
                TaskStatusActor.Assignee,
                WorkTaskStatus.IN_PROGRESS,
                "start",
                WorkTaskStatus.NEW);
        }

        public async Task<ApiResponse> SubmitAsync(Guid id)
        {
            return await ChangeStatusCoreAsync(
                id,
                TaskStatusActor.Assignee,
                WorkTaskStatus.WAITING_EVALUATION,
                "submit",
                requireResultDescription: true,
                allowEvaluatingPeriod: true,
                allowedCurrentStatuses:
                [
                    WorkTaskStatus.IN_PROGRESS,
                    WorkTaskStatus.REVISION_REQUIRED
                ]);
        }

        public async Task<ApiResponse> CancelAsync(Guid id)
        {
            return await ChangeStatusAsync(
                id,
                TaskStatusActor.Assigner,
                WorkTaskStatus.CANCELLED,
                "cancel",
                WorkTaskStatus.NEW,
                WorkTaskStatus.IN_PROGRESS,
                WorkTaskStatus.WAITING_EVALUATION,
                WorkTaskStatus.REVISION_REQUIRED);
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Period));
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var taskLockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (taskLockResponse != null)
            {
                return taskLockResponse;
            }

            await _unitOfWork.WorkTasks.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete task successfully");
        }

        private async Task<ApiResponse> ChangeStatusAsync(
            Guid id,
            TaskStatusActor actor,
            WorkTaskStatus nextStatus,
            string actionName,
            params WorkTaskStatus[] allowedCurrentStatuses)
        {
            return await ChangeStatusCoreAsync(
                id,
                actor,
                nextStatus,
                actionName,
                requireResultDescription: false,
                allowEvaluatingPeriod: false,
                allowedCurrentStatuses);
        }

        private async Task<ApiResponse> ChangeStatusCoreAsync(
            Guid id,
            TaskStatusActor actor,
            WorkTaskStatus nextStatus,
            string actionName,
            bool requireResultDescription,
            bool allowEvaluatingPeriod,
            params WorkTaskStatus[] allowedCurrentStatuses)
        {
            var response = new ApiResponse();
            ClaimDTO claim;
            try
            {
                claim = _claimService.GetUserClaim();
            }
            catch
            {
                return response.SetBadRequest(message: "User claim not found");
            }

            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                query => query.Include(x => x.Period));
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var lockResponse = EvaluationPeriodLockPolicy.ValidateUnlocked(task.Period);
            if (lockResponse != null)
            {
                return lockResponse;
            }

            if (actor == TaskStatusActor.Assignee && task.AssigneeId != claim.Id)
            {
                return response.SetBadRequest(message: $"Only assignee can {actionName} this task");
            }

            if (actor == TaskStatusActor.Assigner && task.AssignedBy != claim.Id)
            {
                return response.SetBadRequest(message: $"Only assigner can {actionName} this task");
            }

            if (!allowedCurrentStatuses.Contains(task.Status))
            {
                var allowedStatuses = string.Join(", ", allowedCurrentStatuses.Select(x => x.ToString()));
                return response.SetBadRequest(message: $"Only {allowedStatuses} task can be changed to {nextStatus}");
            }

            if (task.Period.Status != PeriodStatus.ACTIVE
                && (!allowEvaluatingPeriod || task.Period.Status != PeriodStatus.EVALUATING))
            {
                return response.SetBadRequest(message: allowEvaluatingPeriod
                    ? "Only tasks in ACTIVE or EVALUATING periods can change status"
                    : "Only tasks in active evaluation periods can change status");
            }

            if (requireResultDescription && string.IsNullOrWhiteSpace(task.ResultDescription))
            {
                return response.SetBadRequest(message: "Result description is required before submit");
            }

            task.Status = nextStatus;
            task.ModifiedDate = VietnamTime.Now;

            await _unitOfWork.SaveChangeAsync();

            return response.SetOk($"{nextStatus} task successfully");
        }

        private enum TaskStatusActor
        {
            Assignee,
            Assigner
        }

        private static Microsoft.EntityFrameworkCore.Query.IIncludableQueryable<WorkTask, object?> IncludeTaskDetails(IQueryable<WorkTask> query)
        {
            return query
                .Include(x => x.Period)
                    .ThenInclude(x => x.Organization)
                .Include(x => x.WorkTemplate)
                    .ThenInclude(x => x!.WorkCategory)
                        .ThenInclude(x => x.Organization)
                .Include(x => x.Assigner)
                    .ThenInclude(x => x.Role)
                .Include(x => x.Assigner)
                    .ThenInclude(x => x.Organization)
                .Include(x => x.Assignee)
                    .ThenInclude(x => x.Role)
                .Include(x => x.Assignee)
                    .ThenInclude(x => x.Organization);
        }
    }
}

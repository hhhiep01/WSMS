using Application.Common;
using Application.Interface;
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

        public async Task<ApiResponse> GetAllAsync()
        {
            var response = new ApiResponse();
            var tasks = await _unitOfWork.WorkTasks.GetAllAsync(
                null,
                IncludeTaskDetails);

            return response.SetOk(_mapper.Map<IEnumerable<TaskResponse>>(tasks));
        }

        public async Task<ApiResponse> GetMyTasksAsync()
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

            var tasks = await _unitOfWork.WorkTasks.GetAllAsync(
                x => x.AssigneeId == claim.Id,
                IncludeTaskDetails);

            return response.SetOk(_mapper.Map<IEnumerable<TaskResponse>>(tasks));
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

            if (!CanCreateTask(assigner.Role?.Code))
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

            var validationResponse = ValidateCreateRequest(request, period, template);
            if (validationResponse != null)
            {
                return validationResponse;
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

            var task = await _unitOfWork.WorkTasks.GetAsync(x => x.Id == id);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            var validationResponse = await ValidateRequestAsync(request);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            _mapper.Map(request, task);
            task.AssignedBy = claim.Id;
            task.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update task successfully");
        }

        public async Task<ApiResponse> StartAsync(Guid id)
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

            if (task.AssigneeId != claim.Id)
            {
                return response.SetBadRequest(message: "Only assignee can start this task");
            }

            if (task.Status != WorkTaskStatus.NEW)
            {
                return response.SetBadRequest(message: "Only NEW task can be started");
            }

            if (task.Period.Status != PeriodStatus.ACTIVE)
            {
                return response.SetBadRequest(message: "Only tasks in active evaluation periods can be started");
            }

            task.Status = WorkTaskStatus.IN_PROGRESS;
            task.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Start task successfully");
        }

        public async Task<ApiResponse> DeleteAsync(Guid id)
        {
            var response = new ApiResponse();
            var task = await _unitOfWork.WorkTasks.GetAsync(x => x.Id == id);
            if (task == null)
            {
                return response.SetNotFound(message: "Task not found");
            }

            await _unitOfWork.WorkTasks.RemoveByIdAsync(id);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Delete task successfully");
        }

        private ApiResponse? ValidateCreateRequest(CreateTaskRequest request, EvaluationPeriod period, WorkTemplate template)
        {
            if (request.PeriodId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Period is required");
            }

            if (request.WorkTemplateId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Work template is required");
            }

            if (request.AssigneeId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Assignee is required");
            }

            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return new ApiResponse().SetBadRequest(message: "Task title is required");
            }

            if (request.Title.Trim().Length > 500)
            {
                return new ApiResponse().SetBadRequest(message: "Task title must be 500 characters or less");
            }

            if (request.AssignedDate > request.DueDate)
            {
                return new ApiResponse().SetBadRequest(message: "Assigned date must be less than or equal to due date");
            }

            if (request.AssignedDate < period.StartDate || request.AssignedDate > period.EndDate)
            {
                return new ApiResponse().SetBadRequest(message: "Assigned date must be within the evaluation period");
            }

            if (request.DueDate > period.EndDate)
            {
                return new ApiResponse().SetBadRequest(message: "Due date must not exceed the evaluation period");
            }

            if (template.BaseScore < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Work template base score must be greater than or equal to 0");
            }

            if (template.DifficultyPercent < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Work template difficulty percent must be greater than or equal to 0");
            }

            return null;
        }

        private async Task<ApiResponse?> ValidateRequestAsync(UpdateTaskRequest request)
        {
            return await ValidateRequestAsync(
                request.PeriodId,
                request.WorkTemplateId,
                request.AssigneeId,
                request.Title,
                request.WorkType,
                request.AssignedDate,
                request.DueDate,
                request.CompletedDate,
                request.BaseScore,
                request.DifficultyPercent,
                request.ProgressPercent,
                request.Status);
        }

        private async Task<ApiResponse?> ValidateRequestAsync(
            Guid periodId,
            Guid? workTemplateId,
            Guid assigneeId,
            string title,
            WorkType workType,
            DateOnly assignedDate,
            DateOnly dueDate,
            DateOnly? completedDate,
            decimal baseScore,
            decimal difficultyPercent,
            decimal progressPercent,
            string status)
        {
            if (periodId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Period is required");
            }

            if (await _unitOfWork.EvaluationPeriods.GetAsync(x => x.Id == periodId) == null)
            {
                return new ApiResponse().SetBadRequest(message: "Period not found");
            }

            if (workTemplateId.HasValue && await _unitOfWork.WorkTemplates.GetAsync(x => x.Id == workTemplateId.Value) == null)
            {
                return new ApiResponse().SetBadRequest(message: "Work template not found");
            }

            if (assigneeId == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Assignee is required");
            }

            if (await _unitOfWork.UserAccounts.GetAsync(x => x.Id == assigneeId) == null)
            {
                return new ApiResponse().SetBadRequest(message: "Assignee not found");
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return new ApiResponse().SetBadRequest(message: "Task title is required");
            }

            if (title.Trim().Length > 500)
            {
                return new ApiResponse().SetBadRequest(message: "Task title must be 500 characters or less");
            }

            if (!Enum.TryParse<WorkTaskStatus>(status, true, out _))
            {
                return new ApiResponse().SetBadRequest(message: "Task status is invalid");
            }

            if (dueDate < assignedDate)
            {
                return new ApiResponse().SetBadRequest(message: "Due date must be greater than or equal to assigned date");
            }

            if (completedDate.HasValue && completedDate.Value < assignedDate)
            {
                return new ApiResponse().SetBadRequest(message: "Completed date must be greater than or equal to assigned date");
            }

            if (baseScore < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Base score must be greater than or equal to 0");
            }

            if (difficultyPercent < 0)
            {
                return new ApiResponse().SetBadRequest(message: "Difficulty percent must be greater than or equal to 0");
            }

            if (progressPercent < 0 || progressPercent > 100)
            {
                return new ApiResponse().SetBadRequest(message: "Progress percent must be between 0 and 100");
            }

            return null;
        }

        private static bool CanCreateTask(string? roleCode)
        {
            return string.Equals(roleCode, "TP", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleCode, "PP", StringComparison.OrdinalIgnoreCase);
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

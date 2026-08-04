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

        public TaskService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ApiResponse> GetAllAsync()
        {
            var response = new ApiResponse();
            var tasks = await _unitOfWork.WorkTasks.GetAllAsync(
                null,
                query => query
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
                        .ThenInclude(x => x.Organization));

            return response.SetOk(_mapper.Map<IEnumerable<TaskResponse>>(tasks));
        }

        public async Task<ApiResponse> GetByIdAsync(Guid id)
        {
            var response = new ApiResponse();
            var task = await _unitOfWork.WorkTasks.GetAsync(
                x => x.Id == id,
                query => query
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
                        .ThenInclude(x => x.Organization));

            return task == null
                ? response.SetNotFound(message: "Task not found")
                : response.SetOk(_mapper.Map<TaskResponse>(task));
        }

        public async Task<ApiResponse> CreateAsync(CreateTaskRequest request)
        {
            var response = new ApiResponse();
            var validationResponse = await ValidateRequestAsync(request);
            if (validationResponse != null)
            {
                return validationResponse;
            }

            var task = _mapper.Map<WorkTask>(request);
            await _unitOfWork.WorkTasks.AddAsync(task);
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Create task successfully");
        }

        public async Task<ApiResponse> UpdateAsync(Guid id, UpdateTaskRequest request)
        {
            var response = new ApiResponse();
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
            task.ModifiedDate = VietnamTime.Now;
            await _unitOfWork.SaveChangeAsync();

            return response.SetOk("Update task successfully");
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

        private async Task<ApiResponse?> ValidateRequestAsync(CreateTaskRequest request)
        {
            return await ValidateRequestAsync(
                request.PeriodId,
                request.WorkTemplateId,
                request.AssignedBy,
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

        private async Task<ApiResponse?> ValidateRequestAsync(UpdateTaskRequest request)
        {
            return await ValidateRequestAsync(
                request.PeriodId,
                request.WorkTemplateId,
                request.AssignedBy,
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
            Guid assignedBy,
            Guid assigneeId,
            string title,
            string workType,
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

            if (assignedBy == Guid.Empty)
            {
                return new ApiResponse().SetBadRequest(message: "Assigned by is required");
            }

            if (await _unitOfWork.UserAccounts.GetAsync(x => x.Id == assignedBy) == null)
            {
                return new ApiResponse().SetBadRequest(message: "Assigner not found");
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

            if (!Enum.TryParse<WorkType>(workType, true, out _))
            {
                return new ApiResponse().SetBadRequest(message: "Work type is invalid");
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
    }
}

using Application.Repository;
using Application.Request.Task;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Application.Response.Dashboard;

namespace Infrastructure.Repositories
{
    public class WorkTaskRepository : GenericRepository<WorkTask>, IWorkTaskRepository
    {
        public WorkTaskRepository(AppDbContext context) : base(context)
        {
        }

        public Task<(List<WorkTask> Items, int TotalCount)> GetPagedAsync(
            TaskQueryRequest request,
            Guid? forcedAssigneeId = null,
            Guid? forcedOrganizationId = null,
            WorkTaskStatus? forcedStatus = null)
        {
            var search = request.Search?.Trim().ToLower();
            var assigneeId = forcedAssigneeId ?? request.AssigneeId;
            var organizationId = forcedOrganizationId ?? request.OrganizationId;
            var status = forcedStatus ?? request.Status;

            var query = _db.AsNoTracking()
                .Where(x => (!request.PeriodId.HasValue || x.PeriodId == request.PeriodId)
                    && (!request.WorkTemplateId.HasValue || x.WorkTemplateId == request.WorkTemplateId)
                    && (!organizationId.HasValue || x.Period.OrganizationId == organizationId)
                    && (!request.AssignedBy.HasValue || x.AssignedBy == request.AssignedBy)
                    && (!assigneeId.HasValue || x.AssigneeId == assigneeId)
                    && (!request.WorkType.HasValue || x.WorkType == request.WorkType)
                    && (!status.HasValue || x.Status == status)
                    && (!request.DueDateFrom.HasValue || x.DueDate >= request.DueDateFrom)
                    && (!request.DueDateTo.HasValue || x.DueDate <= request.DueDateTo)
                    && (string.IsNullOrEmpty(search)
                        || x.Title.ToLower().Contains(search)
                        || (x.Description != null && x.Description.ToLower().Contains(search))
                        || (x.ExpectedOutput != null && x.ExpectedOutput.ToLower().Contains(search))
                        || (x.ResultDescription != null && x.ResultDescription.ToLower().Contains(search))
                        || (x.Assignee.FullName != null && x.Assignee.FullName.ToLower().Contains(search))
                        || (x.Assignee.Email != null && x.Assignee.Email.ToLower().Contains(search))))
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
                    .ThenInclude(x => x.Organization)
                .OrderBy(x => x.DueDate)
                .ThenByDescending(x => x.CreatedDate)
                .ThenBy(x => x.Id);

            return ToPagedAsync(query, request.PageNumber, request.PageSize);
        }

        public async Task<bool> TryClaimForEvaluationAsync(
            Guid taskId,
            Guid evaluatorId,
            DateTime modifiedDate)
        {
            var affectedRows = await _db
                .Where(x => x.Id == taskId && x.Status == WorkTaskStatus.WAITING_EVALUATION)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, WorkTaskStatus.REVISION_REQUIRED)
                    .SetProperty(x => x.ModifiedBy, evaluatorId)
                    .SetProperty(x => x.ModifiedDate, modifiedDate));

            return affectedRows == 1;
        }

        public async Task<PersonalTaskCounts> GetPersonalTaskCountsAsync(
            Guid assigneeId,
            Guid periodId,
            DateOnly today,
            DateOnly dueSoonEnd)
        {
            var query = _db.AsNoTracking()
                .Where(x => x.AssigneeId == assigneeId && x.PeriodId == periodId);

            var statusCounts = await query
                .GroupBy(x => x.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            var activeDeadlineTasks = query.Where(x =>
                x.Status != WorkTaskStatus.COMPLETED
                && x.Status != WorkTaskStatus.CANCELLED);

            return new PersonalTaskCounts
            {
                TotalTasks = statusCounts.Values.Sum(),
                NewTasks = GetCount(statusCounts, WorkTaskStatus.NEW),
                InProgressTasks = GetCount(statusCounts, WorkTaskStatus.IN_PROGRESS),
                WaitingEvaluationTasks = GetCount(statusCounts, WorkTaskStatus.WAITING_EVALUATION),
                RevisionRequiredTasks = GetCount(statusCounts, WorkTaskStatus.REVISION_REQUIRED),
                CompletedTasks = GetCount(statusCounts, WorkTaskStatus.COMPLETED),
                CancelledTasks = GetCount(statusCounts, WorkTaskStatus.CANCELLED),
                OverdueTasks = await activeDeadlineTasks.CountAsync(x => x.DueDate < today),
                DueSoonTasks = await activeDeadlineTasks.CountAsync(x => x.DueDate >= today && x.DueDate <= dueSoonEnd)
            };
        }

        public async Task<List<PersonalAttentionTaskResponse>> GetPersonalAttentionTasksAsync(
            Guid assigneeId,
            Guid periodId,
            DateOnly today,
            DateOnly dueSoonEnd,
            int limit)
        {
            var query = _db.AsNoTracking()
                .Where(x => x.AssigneeId == assigneeId && x.PeriodId == periodId)
                .Select(x => new
                {
                    Task = x,
                    IsOverdue = x.Status != WorkTaskStatus.COMPLETED
                        && x.Status != WorkTaskStatus.CANCELLED
                        && x.DueDate < today,
                    IsDueSoon = x.Status != WorkTaskStatus.COMPLETED
                        && x.Status != WorkTaskStatus.CANCELLED
                        && x.DueDate >= today
                        && x.DueDate <= dueSoonEnd,
                    Priority = x.Status == WorkTaskStatus.REVISION_REQUIRED ? 1
                        : x.Status != WorkTaskStatus.COMPLETED
                            && x.Status != WorkTaskStatus.CANCELLED
                            && x.DueDate < today ? 2
                        : x.Status != WorkTaskStatus.COMPLETED
                            && x.Status != WorkTaskStatus.CANCELLED
                            && x.DueDate >= today
                            && x.DueDate <= dueSoonEnd ? 3
                        : x.Status == WorkTaskStatus.NEW ? 4
                        : x.Status == WorkTaskStatus.IN_PROGRESS ? 5 : 6
                })
                .OrderBy(x => x.Priority)
                .ThenBy(x => x.Task.DueDate)
                .ThenByDescending(x => x.Task.CreatedDate)
                .Take(limit);

            return await query.Select(x => new PersonalAttentionTaskResponse
            {
                TaskId = x.Task.Id,
                Title = x.Task.Title,
                PeriodId = x.Task.PeriodId,
                PeriodName = x.Task.Period.Name,
                Status = x.Task.Status,
                ProgressPercent = x.Task.ProgressPercent,
                DueDate = x.Task.DueDate,
                IsOverdue = x.IsOverdue,
                IsDueSoon = x.IsDueSoon
            }).ToListAsync();
        }

        private static int GetCount(Dictionary<WorkTaskStatus, int> counts, WorkTaskStatus status)
        {
            return counts.TryGetValue(status, out var count) ? count : 0;
        }
    }
}

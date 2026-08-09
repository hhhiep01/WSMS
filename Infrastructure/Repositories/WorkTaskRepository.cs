using Application.Repository;
using Application.Request.Task;
using Domain.Entity;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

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
    }
}

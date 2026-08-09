using Application.Request.Common;
using Domain.Enums;

namespace Application.Request.Task
{
    public class TaskQueryRequest : PagedQueryRequest
    {
        public Guid? PeriodId { get; set; }
        public Guid? WorkTemplateId { get; set; }
        public Guid? OrganizationId { get; set; }
        public Guid? AssignedBy { get; set; }
        public Guid? AssigneeId { get; set; }
        public WorkType? WorkType { get; set; }
        public WorkTaskStatus? Status { get; set; }
        public DateOnly? DueDateFrom { get; set; }
        public DateOnly? DueDateTo { get; set; }
    }
}

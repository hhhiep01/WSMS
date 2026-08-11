using Application.Request.Task;
using Domain.Entity;
using Domain.Enums;

namespace Application.Repository
{
    public interface IWorkTaskRepository : IGenericRepository<WorkTask>
    {
        Task<(List<WorkTask> Items, int TotalCount)> GetPagedAsync(
            TaskQueryRequest request,
            Guid? forcedAssigneeId = null,
            Guid? forcedOrganizationId = null,
            WorkTaskStatus? forcedStatus = null);
        Task<bool> TryClaimForEvaluationAsync(Guid taskId, Guid evaluatorId, DateTime modifiedDate);
    }
}

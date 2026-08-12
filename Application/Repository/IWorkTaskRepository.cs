using Application.Request.Task;
using Domain.Entity;
using Domain.Enums;
using Application.Response.Dashboard;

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
        Task<PersonalTaskCounts> GetPersonalTaskCountsAsync(
            Guid assigneeId,
            Guid periodId,
            DateOnly today,
            DateOnly dueSoonEnd);
        Task<List<PersonalAttentionTaskResponse>> GetPersonalAttentionTasksAsync(
            Guid assigneeId,
            Guid periodId,
            DateOnly today,
            DateOnly dueSoonEnd,
            int limit);
    }

    public class PersonalTaskCounts
    {
        public int TotalTasks { get; set; }
        public int NewTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int WaitingEvaluationTasks { get; set; }
        public int RevisionRequiredTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int CancelledTasks { get; set; }
        public int OverdueTasks { get; set; }
        public int DueSoonTasks { get; set; }
    }
}

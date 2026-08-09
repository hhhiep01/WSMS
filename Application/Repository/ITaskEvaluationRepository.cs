using Domain.Entity;

namespace Application.Repository
{
    public interface ITaskEvaluationRepository : IGenericRepository<TaskEvaluation>
    {
        Task<int> GetLastRoundAsync(Guid taskId);
        Task<List<TaskEvaluation>> GetHistoryAsync(Guid taskId);
    }
}

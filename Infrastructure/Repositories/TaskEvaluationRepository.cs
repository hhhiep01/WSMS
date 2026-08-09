using Application.Repository;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class TaskEvaluationRepository : GenericRepository<TaskEvaluation>, ITaskEvaluationRepository
    {
        public TaskEvaluationRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<int> GetLastRoundAsync(Guid taskId)
        {
            return await _db
                .Where(x => x.TaskId == taskId && !x.IsDeleted)
                .MaxAsync(x => (int?)x.EvaluationRound)
                ?? 0;
        }

        public Task<List<TaskEvaluation>> GetHistoryAsync(Guid taskId)
        {
            return _db.AsNoTracking()
                .Where(x => x.TaskId == taskId && !x.IsDeleted)
                .Include(x => x.Evaluator)
                .OrderBy(x => x.EvaluationRound)
                .ThenBy(x => x.EvaluatedAt)
                .ToListAsync();
        }
    }
}

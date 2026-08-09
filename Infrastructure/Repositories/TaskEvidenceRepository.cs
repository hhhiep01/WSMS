using Application.Repository;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories
{
    public class TaskEvidenceRepository : GenericRepository<TaskEvidence>, ITaskEvidenceRepository
    {
        public TaskEvidenceRepository(AppDbContext context) : base(context)
        {
        }

        public Task<List<TaskEvidence>> GetByTaskIdAsync(Guid taskId)
        {
            return _db.AsNoTracking()
                .Where(x => x.TaskId == taskId && !x.IsDeleted)
                .Include(x => x.Uploader)
                .OrderByDescending(x => x.CreatedDate)
                .ThenBy(x => x.Id)
                .ToListAsync();
        }

        public Task<TaskEvidence?> GetWithDetailsAsync(Guid id)
        {
            return _db
                .Include(x => x.Task)
                    .ThenInclude(x => x.Period)
                .Include(x => x.Task)
                    .ThenInclude(x => x.Assignee)
                .Include(x => x.Uploader)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        }
    }
}

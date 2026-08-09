using Domain.Entity;

namespace Application.Repository
{
    public interface ITaskEvidenceRepository : IGenericRepository<TaskEvidence>
    {
        Task<List<TaskEvidence>> GetByTaskIdAsync(Guid taskId);
        Task<TaskEvidence?> GetWithDetailsAsync(Guid id);
    }
}

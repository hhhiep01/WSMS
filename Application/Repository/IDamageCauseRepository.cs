using Application.Request.DamageCause;
using Domain.Entity;

namespace Application.Repository;

public interface IDamageCauseRepository : IGenericRepository<DamageCause>
{
    Task<(List<DamageCause> Items, int TotalCount)> GetPagedAsync(DamageCauseQueryRequest request, bool activeOnly);
    Task<bool> ExistsByCodeAsync(string code, Guid? excludedId = null);
    Task<DamageCause?> LockForSelectionAsync(Guid id);
}

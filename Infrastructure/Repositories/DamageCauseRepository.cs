using Application.Repository;
using Application.Request.DamageCause;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class DamageCauseRepository : GenericRepository<DamageCause>, IDamageCauseRepository
{
    public DamageCauseRepository(AppDbContext context) : base(context) { }

    public async Task<(List<DamageCause> Items, int TotalCount)> GetPagedAsync(DamageCauseQueryRequest request, bool activeOnly)
    {
        var search = request.Search?.Trim().ToLower();
        var query = _db.AsNoTracking().Where(x => !x.IsDeleted
            && (!activeOnly || x.IsActive)
            && (!request.IsActive.HasValue || x.IsActive == request.IsActive)
            && (string.IsNullOrEmpty(search) || x.CauseName.ToLower().Contains(search)
                || (x.CauseCode != null && x.CauseCode.ToLower().Contains(search))));
        var count = await query.CountAsync();
        var offset = ((long)request.PageNumber - 1) * request.PageSize;
        var items = offset >= count ? new List<DamageCause>() : await query
            .OrderBy(x => x.CauseName).ThenBy(x => x.Id).Skip((int)offset).Take(request.PageSize).ToListAsync();
        return (items, count);
    }

    public Task<bool> ExistsByCodeAsync(string code, Guid? excludedId = null) =>
        _db.AnyAsync(x => x.CauseCode == code && (!excludedId.HasValue || x.Id != excludedId));

    // Called inside the RepairRecord transaction: serialize selection against rename/deactivation.
    public async Task<DamageCause?> LockForSelectionAsync(Guid id) =>
        (await _db.FromSqlInterpolated($"SELECT * FROM \"DamageCauses\" WHERE \"Id\" = {id} AND NOT \"IsDeleted\" FOR SHARE")
            .AsNoTracking().ToListAsync()).SingleOrDefault();
}

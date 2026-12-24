using Application.Repository;
using Application.Request.RepairRecord;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories;

public partial class RepairRecordRepository : GenericRepository<RepairRecord>, IRepairRecordRepository
{
    public RepairRecordRepository(AppDbContext context) : base(context) { }

    private IQueryable<RepairRecord> Details() => _db.AsNoTracking()
        .Include(x => x.MaintenancePeriod)
        .Include(x => x.Asset).ThenInclude(x => x.Route)
        .Include(x => x.RepairAction)
        .Include(x => x.ComponentType)
        .Include(x => x.Document)
        .Include(x => x.DamageCause)
        .Include(x => x.CreatedByAccount)
        .Include(x => x.ModifiedByAccount);

    public Task<(List<RepairRecord> Items, int TotalCount)> GetPagedAsync(RepairRecordQueryRequest request, Guid? ownerId)
    {
        var search = request.Search?.Trim().ToLower();
        var query = Details().Where(x => !x.IsDeleted
            && (!ownerId.HasValue || x.CreatedBy == ownerId)
            && (ownerId.HasValue || !request.CreatedBy.HasValue || x.CreatedBy == request.CreatedBy)
            && (!request.PeriodId.HasValue || x.PeriodId == request.PeriodId)
            && (!request.Year.HasValue || x.MaintenancePeriod.Year == request.Year)
            && (!request.Quarter.HasValue || x.MaintenancePeriod.Quarter == request.Quarter)
            && (!request.RouteId.HasValue || x.Asset.RouteId == request.RouteId)
            && (!request.AssetId.HasValue || x.AssetId == request.AssetId)
            && (!request.RepairActionId.HasValue || x.RepairActionId == request.RepairActionId)
            && (!request.ComponentTypeId.HasValue || x.ComponentTypeId == request.ComponentTypeId)
            && (!request.DocumentId.HasValue || x.DocumentId == request.DocumentId)
            && (string.IsNullOrEmpty(search)
                || (x.Asset.SourceCode != null && x.Asset.SourceCode.ToLower().Contains(search))
                || x.Asset.AssetName.ToLower().Contains(search)
                || x.RepairAction.ActionName.ToLower().Contains(search)
                || (x.Cause != null && x.Cause.ToLower().Contains(search))
                || (x.Document != null && x.Document.DocumentNumber != null && x.Document.DocumentNumber.ToLower().Contains(search))))
            .OrderByDescending(x => x.CreatedDate).ThenBy(x => x.Id);
        return ToPagedAsync(query, request.PageNumber, request.PageSize);
    }

    public Task<RepairRecord?> GetByIdWithDetailsAsync(Guid id, Guid? ownerId) =>
        Details().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted
            && (!ownerId.HasValue || x.CreatedBy == ownerId));

    public async Task<RepairRecord?> GetForUpdateAsync(Guid id, Guid? ownerId)
    {
        // Parameterized SQL. Serialize edits/deletes of the same record.
        var rows = ownerId.HasValue
            ? await _db.FromSqlInterpolated($@"SELECT * FROM ""RepairRecords"" WHERE ""Id"" = {id}
                AND created_by = {ownerId.Value} AND NOT is_deleted FOR UPDATE").ToListAsync()
            : await _db.FromSqlInterpolated($@"SELECT * FROM ""RepairRecords"" WHERE ""Id"" = {id}
                AND NOT is_deleted FOR UPDATE").ToListAsync();
        return rows.SingleOrDefault();
    }

    public async Task<MaintenancePeriod?> LockPeriodAsync(Guid id)
    {
        // SHARE conflicts with period UPDATE/DELETE and is held until UoW commit.
        // Therefore a LOCKED period cannot slip between validation and persistence.
        var rows = await _context.MaintenancePeriods.FromSqlInterpolated(
            $@"SELECT * FROM ""MaintenancePeriods"" WHERE ""Id"" = {id} AND NOT is_deleted FOR SHARE")
            .AsNoTracking().ToListAsync();
        return rows.SingleOrDefault();
    }
}

using Application.Request.RepairRecord;
using Application.Request.RepairReport;
using Application.Response.RepairReport;
using Domain.Entity;
namespace Application.Repository;

public interface IRepairRecordRepository : IGenericRepository<RepairRecord>
{
    Task<RepairReportExportData> GetReportExportAsync(RepairReportQueryRequest request, Guid? ownerId);
    Task<RepairReportSummaryResponse> GetReportSummaryAsync(RepairReportQueryRequest request, Guid? ownerId);
    Task<(List<RepairReportDetailItem> Items, int TotalCount)> GetReportDetailsAsync(RepairReportQueryRequest request, Guid? ownerId);
    Task<List<RepairReportByRouteItem>> GetReportByRouteAsync(RepairReportQueryRequest request, Guid? ownerId);
    Task<(List<RepairRecord> Items, int TotalCount)> GetPagedAsync(RepairRecordQueryRequest request, Guid? ownerId);
    Task<RepairRecord?> GetByIdWithDetailsAsync(Guid id, Guid? ownerId);
    // Mutation guards: must be called inside the UnitOfWork transaction.
    Task<RepairRecord?> GetForUpdateAsync(Guid id, Guid? ownerId);
    Task<MaintenancePeriod?> LockPeriodAsync(Guid id);
}

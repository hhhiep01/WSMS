using System.Data;
using Application.Common;
using Application.Request.RepairReport;
using Application.Response.RepairReport;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public partial class RepairRecordRepository
{
    // All report endpoints share this scope, before any paging/projection/grouping.
    // Historical records remain visible even when a related master is inactive.
    private IQueryable<RepairRecord> ApplyReportFilters(RepairReportQueryRequest request, Guid? ownerId)
    {
        var search = request.Search?.Trim().ToLower();
        return _db.AsNoTracking().Where(x => !x.IsDeleted
            && (!ownerId.HasValue || x.CreatedBy == ownerId)
            && (!request.Year.HasValue || x.MaintenancePeriod.Year == request.Year)
            && (!request.Quarter.HasValue || x.MaintenancePeriod.Quarter == request.Quarter)
            && (!request.PeriodId.HasValue || x.PeriodId == request.PeriodId)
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
                || (x.Document != null && x.Document.DocumentNumber != null
                    && x.Document.DocumentNumber.ToLower().Contains(search))));
    }

    public async Task<RepairReportSummaryResponse> GetReportSummaryAsync(RepairReportQueryRequest request, Guid? ownerId)
    {
        // One consistent DB snapshot for scalar metrics and per-unit aggregates.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await _context.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY");
        var query = ApplyReportFilters(request, ownerId);
        var summary = await SummarizeAsync(query);
        await transaction.CommitAsync();
        return summary;
    }

    private static async Task<RepairReportSummaryResponse> SummarizeAsync(IQueryable<RepairRecord> query)
    {
        var summary = await query.GroupBy(x => 1).Select(group => new RepairReportSummaryResponse
        {
            TotalRecords = group.Count(),
            TotalAssets = group.Select(x => x.AssetId).Distinct().Count(),
            TotalRoutes = group.Select(x => x.Asset.RouteId).Distinct().Count(),
            TotalAmount = group.Sum(x => x.AmountSnapshot)
        }).SingleOrDefaultAsync() ?? new RepairReportSummaryResponse();

        summary.QuantityByUnit = await query.GroupBy(x => x.Unit)
            .Select(group => new RepairReportQuantityByUnitItem
            {
                Unit = group.Key,
                Quantity = group.Sum(x => x.Quantity)
            })
            .OrderBy(x => x.Unit).ToListAsync();
        return summary;
    }

    public async Task<(List<RepairReportDetailItem> Items, int TotalCount)> GetReportDetailsAsync(
        RepairReportQueryRequest request, Guid? ownerId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await _context.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY");
        var query = ApplyReportFilters(request, ownerId);
        var count = await query.CountAsync();
        // Cast before multiplication so very large valid page numbers cannot wrap.
        var offset = ((long)request.PageNumber - 1) * request.PageSize;
        if (offset >= count)
        {
            await transaction.CommitAsync();
            return (new List<RepairReportDetailItem>(), count);
        }
        var rows = await ProjectReportDetails(OrderReportDetails(query))
            .Skip((int)offset).Take(request.PageSize).ToListAsync();
        await transaction.CommitAsync();
        return (rows, count);
    }

    public Task<List<RepairReportByRouteItem>> GetReportByRouteAsync(RepairReportQueryRequest request, Guid? ownerId) =>
        GroupByRouteAsync(ApplyReportFilters(request, ownerId));

    private static Task<List<RepairReportByRouteItem>> GroupByRouteAsync(IQueryable<RepairRecord> query) =>
        query
            .GroupBy(x => new { x.Asset.RouteId, x.Asset.Route.RouteCode, x.Asset.Route.RouteName })
            .Select(group => new RepairReportByRouteItem
            {
                RouteId = group.Key.RouteId,
                RouteCode = group.Key.RouteCode,
                RouteName = group.Key.RouteName,
                TotalRecords = group.Count(),
                TotalAssets = group.Select(x => x.AssetId).Distinct().Count(),
                TotalAmount = group.Sum(x => x.AmountSnapshot)
            })
            .OrderBy(x => x.RouteCode).ThenBy(x => x.RouteId).ToListAsync();

    public async Task<RepairReportExportData> GetReportExportAsync(RepairReportQueryRequest request, Guid? ownerId)
    {
        // Both workbook sheets reflect one database snapshot, including live display names.
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await _context.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY");
        var query = ApplyReportFilters(request, ownerId);
        var summary = await SummarizeAsync(query);
        if (summary.TotalRecords > 1_048_575)
            throw new ReportExportException("Too many detail rows for one Excel sheet. Narrow the report filters.");
        var data = new RepairReportExportData
        {
            Summary = summary,
            Routes = await GroupByRouteAsync(query),
            Details = await ProjectReportDetails(OrderReportDetails(query)).ToListAsync()
        };
        await transaction.CommitAsync();
        return data;
    }

    private static IOrderedQueryable<RepairRecord> OrderReportDetails(IQueryable<RepairRecord> query) => query
        .OrderBy(x => x.MaintenancePeriod.Year)
        .ThenBy(x => x.MaintenancePeriod.Quarter)
        .ThenBy(x => x.Asset.Route.RouteCode)
        .ThenBy(x => x.Asset.AssetName)
        .ThenBy(x => x.Asset.SourceCode)
        .ThenBy(x => x.CreatedDate)
        .ThenBy(x => x.Id);

    // Composable projection for future export reuse; no current PriceItem join.
    private static IQueryable<RepairReportDetailItem> ProjectReportDetails(IQueryable<RepairRecord> query) =>
        query.Select(x => new RepairReportDetailItem
        {
            RepairRecordId = x.Id,
            PeriodId = x.PeriodId,
            Year = x.MaintenancePeriod.Year,
            Quarter = x.MaintenancePeriod.Quarter,
            PeriodStatus = x.MaintenancePeriod.Status,
            RouteId = x.Asset.RouteId,
            RouteCode = x.Asset.Route.RouteCode,
            RouteName = x.Asset.Route.RouteName,
            AssetId = x.AssetId,
            AssetSourceCode = x.Asset.SourceCode,
            AssetName = x.Asset.AssetName,
            ManagementSymbol = x.Asset.ManagementSymbol,
            QcvnCode = x.Asset.QcvnCode,
            ComponentTypeId = x.ComponentTypeId,
            ComponentName = x.ComponentType == null ? null : x.ComponentType.ComponentName,
            ComponentSpecification = x.ComponentType == null ? null : x.ComponentType.Specification,
            RepairActionId = x.RepairActionId,
            RepairActionCode = x.RepairAction.ActionCode,
            RepairActionName = x.RepairAction.ActionName,
            Cause = x.Cause,
            Quantity = x.Quantity,
            Unit = x.Unit,
            UnitPriceSnapshot = x.UnitPriceSnapshot,
            AmountSnapshot = x.AmountSnapshot,
            DocumentId = x.DocumentId,
            DocumentNumber = x.Document == null ? null : x.Document.DocumentNumber,
            DocumentName = x.Document == null ? null : x.Document.DocumentName,
            DocumentDate = x.Document == null ? null : x.Document.DocumentDate,
            Note = x.Note,
            CreatedBy = x.CreatedBy,
            CreatedByName = x.CreatedByAccount.FullName,
            CreatedDate = x.CreatedDate
        });
}

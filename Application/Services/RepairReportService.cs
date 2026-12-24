using Application.Interface;
using Application.Request.RepairReport;
using Application.Response;
using Application.Response.RepairReport;
using Microsoft.AspNetCore.Http;

namespace Application.Services;

public class RepairReportService : IRepairReportService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClaimService _claims;
    private readonly IHttpContextAccessor _http;
    private readonly IRepairReportWorkbookWriter _workbookWriter;

    public RepairReportService(IUnitOfWork unitOfWork, IClaimService claims, IHttpContextAccessor http,
        IRepairReportWorkbookWriter workbookWriter)
    {
        _unitOfWork = unitOfWork;
        _claims = claims;
        _http = http;
        _workbookWriter = workbookWriter;
    }

    // Match CRUD ownership: only the authenticated ADMIN principal gets global scope.
    private Guid? OwnerId => _http.HttpContext?.User.IsInRole("ADMIN") == true
        ? null : _claims.GetUserClaim().Id;

    public async Task<ApiResponse> GetSummaryAsync(RepairReportQueryRequest request) =>
        new ApiResponse().SetOk(await _unitOfWork.RepairRecords.GetReportSummaryAsync(request, OwnerId));

    public async Task<ApiResponse> GetDetailsAsync(RepairReportQueryRequest request)
    {
        var (items, totalCount) = await _unitOfWork.RepairRecords.GetReportDetailsAsync(request, OwnerId);
        return new ApiResponse().SetOk(new PagedResult<RepairReportDetailItem>(
            items, totalCount, request.PageNumber, request.PageSize));
    }

    public async Task<ApiResponse> GetByRouteAsync(RepairReportQueryRequest request) =>
        new ApiResponse().SetOk(await _unitOfWork.RepairRecords.GetReportByRouteAsync(request, OwnerId));

    public async Task<(byte[] Content, string FileName)> ExportAsync(RepairReportQueryRequest request)
    {
        var ownerId = OwnerId;
        var data = await _unitOfWork.RepairRecords.GetReportExportAsync(request, ownerId);
        // Only numeric/Guid filter values enter the filename, never unsanitized master names.
        var fileName = $"BaoCaoSuaChua_{request.Year?.ToString() ?? "TatCaNam"}_Q{request.Quarter?.ToString() ?? "ALL"}"
            + (request.RouteId.HasValue ? $"_{request.RouteId.Value:N}" : "") + ".xlsx";
        return (_workbookWriter.Write(request, data, ownerId), fileName);
    }
}

using Application.Request.RepairReport;
using Application.Response;

namespace Application.Interface;

public interface IRepairReportService
{
    Task<(byte[] Content, string FileName)> ExportAsync(RepairReportQueryRequest request);
    Task<ApiResponse> GetSummaryAsync(RepairReportQueryRequest request);
    Task<ApiResponse> GetDetailsAsync(RepairReportQueryRequest request);
    Task<ApiResponse> GetByRouteAsync(RepairReportQueryRequest request);
}

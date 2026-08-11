using Application.Response;
using Application.Response.Report;

namespace Application.Interface
{
    public interface IReportExportService
    {
        Task<ApiResponse> ExportEmployeeEvaluationAsync(Guid periodId, Guid userId);
        Task<ApiResponse> ExportPeriodEvaluationAsync(Guid periodId);
    }
}

namespace Application.Response.RepairReport;

// Internal service/repository transport, not a new HTTP response contract.
public class RepairReportExportData
{
    public RepairReportSummaryResponse Summary { get; init; } = new();
    public List<RepairReportByRouteItem> Routes { get; init; } = new();
    public List<RepairReportDetailItem> Details { get; init; } = new();
}

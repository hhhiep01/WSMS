namespace Application.Response.RepairReport;

public class RepairReportByRouteItem
{
    public Guid RouteId { get; set; }
    public string RouteCode { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public int TotalAssets { get; set; }
    public decimal TotalAmount { get; set; }
}

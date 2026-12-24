namespace Application.Response.RepairReport;

public class RepairReportSummaryResponse
{
    public int TotalRecords { get; set; }
    public int TotalAssets { get; set; }
    public int TotalRoutes { get; set; }
    public decimal TotalAmount { get; set; }
    public List<RepairReportQuantityByUnitItem> QuantityByUnit { get; set; } = new();
}

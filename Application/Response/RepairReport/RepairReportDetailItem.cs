namespace Application.Response.RepairReport;

public class RepairReportDetailItem
{
    public Guid RepairRecordId { get; set; }
    public Guid PeriodId { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string PeriodStatus { get; set; } = string.Empty;
    public Guid RouteId { get; set; }
    public string RouteCode { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public Guid AssetId { get; set; }
    public string? AssetSourceCode { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public string? ManagementSymbol { get; set; }
    public string? QcvnCode { get; set; }
    public Guid? ComponentTypeId { get; set; }
    public string? ComponentName { get; set; }
    public string? ComponentSpecification { get; set; }
    public Guid RepairActionId { get; set; }
    public string? RepairActionCode { get; set; }
    public string RepairActionName { get; set; } = string.Empty;
    public string? Cause { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal AmountSnapshot { get; set; }
    public Guid? DocumentId { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentName { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string? Note { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? CreatedDate { get; set; }
}

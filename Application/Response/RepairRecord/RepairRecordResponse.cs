namespace Application.Response.RepairRecord;

public class RepairRecordResponse
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string PeriodStatus { get; set; } = string.Empty;
    public Guid AssetId { get; set; }
    public string? AssetSourceCode { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public Guid RouteId { get; set; }
    public string? RouteCode { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public Guid? ComponentTypeId { get; set; }
    public string? ComponentName { get; set; }
    public string? ComponentSpecification { get; set; }
    public Guid RepairActionId { get; set; }
    public string RepairActionName { get; set; } = string.Empty;
    public Guid? PriceItemId { get; set; }
    public Guid? DocumentId { get; set; }
    public string? DocumentNumber { get; set; }
    public string? DocumentName { get; set; }
    public string? Cause { get; set; }
    public Guid? DamageCauseId { get; set; }
    public string? DamageCauseName { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal AmountSnapshot { get; set; }
    public string? Note { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? CreatedDate { get; set; }
    public Guid? ModifiedBy { get; set; }
    public string? ModifiedByName { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

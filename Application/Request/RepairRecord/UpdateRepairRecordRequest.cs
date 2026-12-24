namespace Application.Request.RepairRecord;

public class UpdateRepairRecordRequest
{
    public Guid PeriodId { get; set; }
    public Guid AssetId { get; set; }
    public Guid RepairActionId { get; set; }
    public Guid? ComponentTypeId { get; set; }
    public Guid? DocumentId { get; set; }
    public string? Cause { get; set; }
    public Guid? DamageCauseId { get; set; }
    public decimal Quantity { get; set; }
    public string? Note { get; set; }
}

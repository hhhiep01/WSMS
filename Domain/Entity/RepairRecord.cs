namespace Domain.Entity;

public class RepairRecord : Base
{
    public Guid Id { get; set; }
    public Guid PeriodId { get; set; }
    public MaintenancePeriod MaintenancePeriod { get; set; } = null!;
    public Guid AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public Guid RepairActionId { get; set; }
    public RepairAction RepairAction { get; set; } = null!;
    public Guid? ComponentTypeId { get; set; }
    public ComponentType? ComponentType { get; set; }
    public Guid? PriceItemId { get; set; }
    public PriceItem? PriceItem { get; set; }
    public Guid? DocumentId { get; set; }
    public Document? Document { get; set; }
    public string? Cause { get; set; }
    public Guid? DamageCauseId { get; set; }
    public DamageCause? DamageCause { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPriceSnapshot { get; set; }
    public decimal AmountSnapshot { get; set; }
    public string? Note { get; set; }
    public UserAccount CreatedByAccount { get; set; } = null!;
    public UserAccount? ModifiedByAccount { get; set; }
}

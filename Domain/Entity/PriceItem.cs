namespace Domain.Entity;

public class PriceItem : Base
{
    public Guid Id { get; set; }

    public Guid RepairActionId { get; set; }
    public RepairAction RepairAction { get; set; } = null!;

    public int Year { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string? Note { get; set; }
}

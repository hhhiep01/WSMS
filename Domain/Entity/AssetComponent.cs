namespace Domain.Entity;

public class AssetComponent : Base
{
    public Guid Id { get; set; }

    public Guid AssetId { get; set; }
    public Asset Asset { get; set; } = null!;

    public Guid ComponentTypeId { get; set; }
    public ComponentType ComponentType { get; set; } = null!;

    public decimal Quantity { get; set; }
    public string? Note { get; set; }
}

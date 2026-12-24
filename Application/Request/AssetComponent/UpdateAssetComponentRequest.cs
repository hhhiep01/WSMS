namespace Application.Request.AssetComponent;

public class UpdateAssetComponentRequest
{
    public Guid AssetId { get; set; }
    public Guid ComponentTypeId { get; set; }
    public decimal Quantity { get; set; }
    public string? Note { get; set; }
}

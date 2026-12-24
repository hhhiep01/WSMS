namespace Application.Response.AssetComponent;

public class AssetComponentResponse
{
    public Guid Id { get; set; }

    public Guid AssetId { get; set; }
    public string? AssetCode { get; set; }
    public string AssetName { get; set; } = string.Empty;

    public Guid ComponentTypeId { get; set; }
    public string? ComponentGroup { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string? DefaultUnit { get; set; }

    public decimal Quantity { get; set; }
    public string? Note { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

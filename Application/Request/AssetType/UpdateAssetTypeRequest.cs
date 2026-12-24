namespace Application.Request.AssetType;

public class UpdateAssetTypeRequest
{
    public string? TypeCode { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

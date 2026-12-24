namespace Application.Request.AssetType;

public class CreateAssetTypeRequest
{
    public string? TypeCode { get; set; }
    public string TypeName { get; set; } = string.Empty;
}

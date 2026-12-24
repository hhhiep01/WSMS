namespace Application.Response.AssetType;

public class AssetTypeResponse
{
    public Guid Id { get; set; }
    public string? TypeCode { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

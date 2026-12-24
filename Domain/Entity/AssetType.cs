namespace Domain.Entity;

public class AssetType : Base
{
    public Guid Id { get; set; }
    public string? TypeCode { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

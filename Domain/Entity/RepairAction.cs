namespace Domain.Entity;

public class RepairAction : Base
{
    public Guid Id { get; set; }

    public Guid? AssetTypeId { get; set; }
    public AssetType? AssetType { get; set; }

    public string? ActionCode { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string? DefaultUnit { get; set; }
    public bool IsActive { get; set; } = true;
}

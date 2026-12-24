namespace Application.Response.RepairAction;

public class RepairActionResponse
{
    public Guid Id { get; set; }
    public Guid? AssetTypeId { get; set; }
    public string? AssetTypeName { get; set; }
    public string? ActionCode { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string? DefaultUnit { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

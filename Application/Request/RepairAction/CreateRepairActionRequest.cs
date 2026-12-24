namespace Application.Request.RepairAction;

public class CreateRepairActionRequest
{
    public Guid? AssetTypeId { get; set; }
    public string? ActionCode { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string? DefaultUnit { get; set; }
}

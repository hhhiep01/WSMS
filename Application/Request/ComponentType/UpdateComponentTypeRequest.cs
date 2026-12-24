namespace Application.Request.ComponentType;

public class UpdateComponentTypeRequest
{
    public string? ComponentGroup { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string? DefaultUnit { get; set; }
    public bool IsActive { get; set; }
}

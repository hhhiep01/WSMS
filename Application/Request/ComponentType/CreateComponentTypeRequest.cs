namespace Application.Request.ComponentType;

public class CreateComponentTypeRequest
{
    public string? ComponentGroup { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string? DefaultUnit { get; set; }
}

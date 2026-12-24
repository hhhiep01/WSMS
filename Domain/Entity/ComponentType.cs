namespace Domain.Entity;

public class ComponentType : Base
{
    public Guid Id { get; set; }
    public string? ComponentGroup { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string? DefaultUnit { get; set; }
    public bool IsActive { get; set; } = true;
}

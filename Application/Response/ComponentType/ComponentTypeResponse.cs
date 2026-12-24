namespace Application.Response.ComponentType;

public class ComponentTypeResponse
{
    public Guid Id { get; set; }
    public string? ComponentGroup { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string? Specification { get; set; }
    public string? DefaultUnit { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

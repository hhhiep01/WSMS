using Application.Request.Common;

namespace Application.Request.ComponentType;

public class ComponentTypeQueryRequest : PagedQueryRequest
{
    public bool? IsActive { get; set; }
    public string? ComponentGroup { get; set; }
}

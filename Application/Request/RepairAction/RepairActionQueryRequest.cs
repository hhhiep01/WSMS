using Application.Request.Common;

namespace Application.Request.RepairAction;

public class RepairActionQueryRequest : PagedQueryRequest
{
    public Guid? AssetTypeId { get; set; }
    public bool? IsActive { get; set; }
}

using Application.Request.Common;

namespace Application.Request.Asset;

public class AssetQueryRequest : PagedQueryRequest
{
    public Guid? RouteId { get; set; }
    public Guid? AssetTypeId { get; set; }
    public bool? IsActive { get; set; }
}

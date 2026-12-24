using Application.Request.Common;

namespace Application.Request.AssetComponent;

public class AssetComponentQueryRequest : PagedQueryRequest
{
    public Guid? AssetId { get; set; }
    public Guid? ComponentTypeId { get; set; }
}

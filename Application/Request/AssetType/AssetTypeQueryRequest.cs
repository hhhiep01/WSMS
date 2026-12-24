using Application.Request.Common;

namespace Application.Request.AssetType;

public class AssetTypeQueryRequest : PagedQueryRequest
{
    public bool? IsActive { get; set; }
}

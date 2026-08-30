using Application.Request.Common;

namespace Application.Request.Route;

public class RouteQueryRequest : PagedQueryRequest
{
    public bool? IsActive { get; set; }
}

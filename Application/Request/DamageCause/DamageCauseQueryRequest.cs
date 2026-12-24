using Application.Request.Common;

namespace Application.Request.DamageCause;

public class DamageCauseQueryRequest : PagedQueryRequest
{
    public bool? IsActive { get; set; }
}

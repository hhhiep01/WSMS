using Application.Request.Common;

namespace Application.Request.PriceItem;

public class PriceItemQueryRequest : PagedQueryRequest
{
    public Guid? RepairActionId { get; set; }
    public int? Year { get; set; }
}

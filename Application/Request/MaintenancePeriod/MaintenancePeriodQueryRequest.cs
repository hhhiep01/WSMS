using Application.Request.Common;

namespace Application.Request.MaintenancePeriod;

public class MaintenancePeriodQueryRequest : PagedQueryRequest
{
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public string? Status { get; set; }
}

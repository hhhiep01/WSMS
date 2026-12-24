using Application.Request.Common;

namespace Application.Request.RepairReport;

public class RepairReportQueryRequest : PagedQueryRequest
{
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public Guid? PeriodId { get; set; }
    public Guid? RouteId { get; set; }
    public Guid? AssetId { get; set; }
    public Guid? RepairActionId { get; set; }
    public Guid? ComponentTypeId { get; set; }
    public Guid? DocumentId { get; set; }
}

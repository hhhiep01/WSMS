using Application.Request.Common;
namespace Application.Request.RepairRecord;

public class RepairRecordQueryRequest : PagedQueryRequest
{
    public Guid? PeriodId { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public Guid? RouteId { get; set; }
    public Guid? AssetId { get; set; }
    public Guid? RepairActionId { get; set; }
    public Guid? ComponentTypeId { get; set; }
    public Guid? DocumentId { get; set; }
    public Guid? CreatedBy { get; set; }
}

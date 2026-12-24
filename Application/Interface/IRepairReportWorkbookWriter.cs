using Application.Request.RepairReport;
using Application.Response.RepairReport;

namespace Application.Interface;

public interface IRepairReportWorkbookWriter
{
    byte[] Write(RepairReportQueryRequest request, RepairReportExportData data, Guid? ownerId);
}

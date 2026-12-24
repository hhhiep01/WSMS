using Application.Request.Common;
namespace Application.Request.Document;
public class DocumentQueryRequest : PagedQueryRequest
{
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}

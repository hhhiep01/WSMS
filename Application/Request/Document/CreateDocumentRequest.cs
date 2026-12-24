namespace Application.Request.Document;
public class CreateDocumentRequest
{
    public string? DocumentNumber { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string? Note { get; set; }
}

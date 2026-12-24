namespace Application.Response.Document;
public class DocumentResponse
{
    public Guid Id { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? Note { get; set; }
    public Guid? CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

namespace Domain.Entity;
public class Document : Base
{
    public Guid Id { get; set; }
    public string? DocumentNumber { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? Note { get; set; }
    public UserAccount CreatedByAccount { get; set; } = null!;
}

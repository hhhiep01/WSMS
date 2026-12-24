namespace Application.Response.PriceItem;

public class PriceItemResponse
{
    public Guid Id { get; set; }
    public Guid RepairActionId { get; set; }
    public string? RepairActionCode { get; set; }
    public string RepairActionName { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string? Note { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

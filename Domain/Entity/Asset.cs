namespace Domain.Entity;

public class Asset : Base
{
    public Guid Id { get; set; }

    public Guid RouteId { get; set; }
    public Route Route { get; set; } = null!;

    public Guid? AssetTypeId { get; set; }
    public AssetType? AssetType { get; set; }

    public string? SourceCode { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public string? ManagementSymbol { get; set; }
    public string? QcvnCode { get; set; }

    public string? GisChainage { get; set; }
    public string? GisBank { get; set; }
    public decimal? GisX { get; set; }
    public decimal? GisY { get; set; }

    public string? PortcoastChainage { get; set; }
    public string? PortcoastBank { get; set; }
    public decimal? PortcoastX { get; set; }
    public decimal? PortcoastY { get; set; }

    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;
}

namespace Application.SeedData;

public sealed class ExcelSeedReport
{
    public required string WorkbookPath { get; init; }
    public required string WorksheetName { get; init; }
    public required string WorksheetDimension { get; init; }
    public required string HeaderRows { get; init; }
    public int DataStartRow { get; init; }
    public int DataEndRow { get; init; }
    public bool DryRun { get; init; }
    public bool Reset { get; init; }

    public int RoutesParsed { get; set; }
    public int AssetTypesParsed { get; set; }
    public int ComponentTypesParsed { get; set; }
    public int AssetsParsed { get; set; }
    public int AssetComponentsParsed { get; set; }
    public int RowsSkipped { get; set; }

    public int RoutesCreated { get; set; }
    public int RoutesUpdated { get; set; }
    public int AssetTypesCreated { get; set; }
    public int AssetTypesUpdated { get; set; }
    public int ComponentTypesCreated { get; set; }
    public int ComponentTypesUpdated { get; set; }
    public int AssetsCreated { get; set; }
    public int AssetComponentsCreated { get; set; }

    public IList<ExcelSeedWarning> Warnings { get; } = new List<ExcelSeedWarning>();
}

public sealed record ExcelSeedWarning(
    int? RowNumber,
    string Code,
    string Message);

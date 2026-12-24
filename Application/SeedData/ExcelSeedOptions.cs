namespace Application.SeedData;

public sealed record ExcelSeedOptions(
    string WorkbookPath,
    string WorksheetName,
    string EnvironmentName,
    bool Reset,
    bool DryRun);

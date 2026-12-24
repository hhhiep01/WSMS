using Application.SeedData;

namespace API;

internal sealed class SeedExcelCommand
{
    private const string DefaultWorkbookRelativePath =
        "Infrastructure/SeedData/Copy of Trạm 1 đã chỉnh sửa và bổ sung -- "
        + "Tổng hợp báo hiệu theo Postcoad.23.9.2025 (1).xlsx";

    public const string WorksheetName = "THBH chi tiet_2025_Trạm 1";

    private SeedExcelCommand(
        bool requested,
        string? workbookPath,
        bool reset,
        bool dryRun,
        string[] hostArguments)
    {
        Requested = requested;
        WorkbookPath = workbookPath;
        Reset = reset;
        DryRun = dryRun;
        HostArguments = hostArguments;
    }

    public bool Requested { get; }
    public string? WorkbookPath { get; }
    public bool Reset { get; }
    public bool DryRun { get; }
    public string[] HostArguments { get; }

    public static SeedExcelCommand Parse(string[] arguments)
    {
        var requested = false;
        string? workbookPath = null;
        var reset = false;
        var dryRun = false;
        var hostArguments = new List<string>();

        for (var index = 0; index < arguments.Length; index++)
        {
            var argument = arguments[index];
            if (string.Equals(argument, "--seed-excel", StringComparison.OrdinalIgnoreCase))
            {
                requested = true;
                if (index + 1 < arguments.Length
                    && !arguments[index + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    workbookPath = arguments[++index];
                }

                continue;
            }

            const string seedPrefix = "--seed-excel=";
            if (argument.StartsWith(seedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                requested = true;
                workbookPath = argument[seedPrefix.Length..];
                continue;
            }

            if (string.Equals(argument, "--reset", StringComparison.OrdinalIgnoreCase))
            {
                reset = true;
                continue;
            }

            if (string.Equals(argument, "--dry-run", StringComparison.OrdinalIgnoreCase))
            {
                dryRun = true;
                continue;
            }

            hostArguments.Add(argument);
        }

        if (!requested && (reset || dryRun))
        {
            throw new ArgumentException(
                "--reset and --dry-run may only be used with --seed-excel.");
        }

        return new SeedExcelCommand(
            requested,
            workbookPath,
            reset,
            dryRun,
            hostArguments.ToArray());
    }

    public string ResolveWorkbookPath(string contentRootPath)
    {
        var configuredPath = string.IsNullOrWhiteSpace(WorkbookPath)
            ? DefaultWorkbookRelativePath
            : WorkbookPath.Trim();

        if (Path.IsPathRooted(configuredPath))
        {
            return Path.GetFullPath(configuredPath);
        }

        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), configuredPath)),
            Path.GetFullPath(Path.Combine(contentRootPath, configuredPath)),
            Path.GetFullPath(Path.Combine(contentRootPath, "..", configuredPath))
        };

        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }

    public static void PrintReport(ExcelSeedReport report)
    {
        Console.WriteLine(report.DryRun
            ? "Excel seed dry-run completed"
            : "Excel seed completed");
        Console.WriteLine();
        Console.WriteLine($"Workbook: {report.WorkbookPath}");
        Console.WriteLine($"Worksheet: {report.WorksheetName}");
        Console.WriteLine($"Worksheet dimension: {report.WorksheetDimension}");
        Console.WriteLine($"Header rows: {report.HeaderRows}");
        Console.WriteLine($"Visible data rows: {report.DataStartRow}-{report.DataEndRow}");
        Console.WriteLine($"Reset requested: {report.Reset}");
        Console.WriteLine();
        Console.WriteLine(report.DryRun
            ? $"Routes parsed: {report.RoutesParsed}"
            : $"Routes parsed: {report.RoutesParsed}; created: {report.RoutesCreated}; updated: {report.RoutesUpdated}");
        Console.WriteLine(report.DryRun
            ? $"AssetTypes inferred: {report.AssetTypesParsed}"
            : $"AssetTypes inferred: {report.AssetTypesParsed}; created: {report.AssetTypesCreated}; updated: {report.AssetTypesUpdated}");
        Console.WriteLine(report.DryRun
            ? $"ComponentTypes parsed: {report.ComponentTypesParsed}"
            : $"ComponentTypes parsed: {report.ComponentTypesParsed}; created: {report.ComponentTypesCreated}; updated: {report.ComponentTypesUpdated}");
        Console.WriteLine(report.DryRun
            ? $"Assets parsed: {report.AssetsParsed}"
            : $"Assets parsed: {report.AssetsParsed}; created: {report.AssetsCreated}");
        Console.WriteLine(report.DryRun
            ? $"AssetComponents parsed: {report.AssetComponentsParsed}"
            : $"AssetComponents parsed: {report.AssetComponentsParsed}; created: {report.AssetComponentsCreated}");
        Console.WriteLine($"Rows skipped: {report.RowsSkipped}");
        Console.WriteLine();
        Console.WriteLine($"Warnings: {report.Warnings.Count}");

        foreach (var group in report.Warnings
            .GroupBy(x => x.Code)
            .OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        if (report.Warnings.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Warning details:");
        foreach (var warning in report.Warnings)
        {
            var location = warning.RowNumber.HasValue
                ? $"Row {warning.RowNumber.Value}"
                : "Workbook";
            Console.WriteLine($"  {location} [{warning.Code}]: {warning.Message}");
        }
    }
}

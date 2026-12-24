using Application.Common;
using Application.Interface;
using Application.SeedData;
using ClosedXML.Excel;
using Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Infrastructure.Seed;

public sealed class ExcelMasterDataSeeder : IExcelMasterDataSeeder
{
    private const int HeaderStartRow = 4;
    private const int HeaderEndRow = 9;
    private const int FirstComponentColumn = 17; // Q
    private const int LastComponentColumn = 56; // BD
    private const int LastImportedColumn = 57; // BE

    private const string ShoreSignTypeCode = "SHORE_SIGN";
    private const string BuoyTypeCode = "BUOY";
    private const string BridgeSignTypeCode = "BRIDGE_SIGN";
    private const string LightPoleTypeCode = "LIGHT_POLE";
    private const string NavigationLightTypeCode = "NAVIGATION_LIGHT";

    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    private readonly AppDbContext _context;
    private readonly ILogger<ExcelMasterDataSeeder> _logger;

    public ExcelMasterDataSeeder(
        AppDbContext context,
        ILogger<ExcelMasterDataSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ExcelSeedReport> SeedAsync(
        ExcelSeedOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.WorkbookPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.WorksheetName);

        var parsed = ParseWorkbook(options);
        var report = parsed.Report;

        if (options.DryRun)
        {
            return report;
        }

        if (!string.Equals(
            options.EnvironmentName,
            "Development",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Excel master-data writes are allowed only in the Development environment.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (options.Reset)
            {
                await ResetMasterDataAsync(cancellationToken);
            }
            else if (await _context.Assets.AnyAsync(cancellationToken)
                || await _context.AssetComponents.AnyAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "Assets or AssetComponents already exist. The workbook has duplicate and missing "
                    + "SourceCode values, so a safe Asset upsert key does not exist. Re-run with "
                    + "--reset in Development after confirming that the demo master data may be replaced.");
            }

            await PersistAsync(parsed, report, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return report;
    }

    private ParsedWorkbook ParseWorkbook(ExcelSeedOptions options)
    {
        if (!File.Exists(options.WorkbookPath))
        {
            throw new FileNotFoundException(
                "Excel seed workbook was not found.",
                options.WorkbookPath);
        }

        using var workbook = new XLWorkbook(options.WorkbookPath);
        if (!workbook.TryGetWorksheet(options.WorksheetName, out var worksheet))
        {
            var availableSheets = string.Join(
                ", ",
                workbook.Worksheets.Select(x => x.Name));
            throw new InvalidOperationException(
                $"Worksheet '{options.WorksheetName}' was not found. Available worksheets: "
                + availableSheets);
        }

        ValidateHeaderStructure(worksheet);

        var dataStartRow = FindDataStartRow(worksheet);
        var dataEndRow = FindDataEndRow(worksheet);
        if (dataStartRow <= HeaderEndRow || dataEndRow < dataStartRow)
        {
            throw new InvalidOperationException(
                "The visible worksheet data region could not be identified.");
        }

        var report = new ExcelSeedReport
        {
            WorkbookPath = Path.GetFullPath(options.WorkbookPath),
            WorksheetName = worksheet.Name,
            WorksheetDimension = worksheet.RangeUsed()?.RangeAddress.ToString() ?? "Unknown",
            HeaderRows = $"{HeaderStartRow}-{HeaderEndRow}",
            DataStartRow = dataStartRow,
            DataEndRow = dataEndRow,
            DryRun = options.DryRun,
            Reset = options.Reset
        };

        report.Warnings.Add(new ExcelSeedWarning(
            null,
            "MAPPING_GAP",
            "Excel columns B (Lắp 2020), C (local sequence), and D (Postcoast sequence) "
            + "have no fields in the current Asset entity and are not imported."));
        report.Warnings.Add(new ExcelSeedWarning(
            null,
            "MAPPING_GAP",
            "The component headers do not provide reliable default units; "
            + "ComponentType.DefaultUnit is left null."));

        var parsed = new ParsedWorkbook(report);
        var componentHeaders = BuildComponentHeaders(worksheet);
        var summaryRows = Enumerable.Range(dataStartRow, dataEndRow - dataStartRow + 1)
            .Where(row => !worksheet.Row(row).IsHidden)
            .Where(row => GetOptionalText(worksheet.Cell(row, 1)) != null)
            .ToArray();

        if (summaryRows.Length == 0)
        {
            throw new InvalidOperationException(
                "No visible summary/group rows were found in column A.");
        }

        for (var blockIndex = 0; blockIndex < summaryRows.Length; blockIndex++)
        {
            var summaryRow = summaryRows[blockIndex];
            var blockEnd = blockIndex + 1 < summaryRows.Length
                ? summaryRows[blockIndex + 1] - 1
                : dataEndRow;

            ParseRouteBlock(
                worksheet,
                summaryRow,
                blockEnd,
                componentHeaders,
                parsed);
        }

        AddDuplicateSourceCodeWarnings(parsed);

        report.RoutesParsed = parsed.Routes.Count;
        report.AssetTypesParsed = parsed.AssetTypes.Count;
        report.ComponentTypesParsed = parsed.ComponentTypes.Count;
        report.AssetsParsed = parsed.Assets.Count;
        report.AssetComponentsParsed = parsed.Assets.Sum(x => x.Components.Count);

        return parsed;
    }

    private static void ValidateHeaderStructure(IXLWorksheet worksheet)
    {
        RequireHeader(worksheet, 4, 5, "Tên");
        RequireHeader(worksheet, 4, 17, "SỐ LƯỢNG");
        RequireHeader(worksheet, 4, 57, "Ghi chú");

        var componentHeaderCount = Enumerable.Range(
                FirstComponentColumn,
                LastComponentColumn - FirstComponentColumn + 1)
            .Count(column => GetHeaderText(worksheet, 7, column) != null
                || GetHeaderText(worksheet, 8, column) != null
                || GetHeaderText(worksheet, 9, column) != null);

        if (componentHeaderCount < 1)
        {
            throw new InvalidOperationException(
                "The component header hierarchy in rows 5-9 could not be identified.");
        }
    }

    private static void RequireHeader(
        IXLWorksheet worksheet,
        int row,
        int column,
        string expectedText)
    {
        var actual = GetHeaderText(worksheet, row, column);
        if (actual == null
            || !actual.Contains(expectedText, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Expected header containing '{expectedText}' at "
                + $"{worksheet.Cell(row, column).Address}, but found '{actual ?? "<blank>"}'.");
        }
    }

    private static int FindDataStartRow(IXLWorksheet worksheet)
    {
        var lastRow = worksheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber()
            ?? HeaderEndRow;

        for (var row = HeaderEndRow + 1; row <= lastRow; row++)
        {
            if (!worksheet.Row(row).IsHidden
                && GetOptionalText(worksheet.Cell(row, 1)) != null)
            {
                return row;
            }
        }

        return 0;
    }

    private static int FindDataEndRow(IXLWorksheet worksheet)
    {
        var lastRow = worksheet.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber()
            ?? 0;

        for (var row = lastRow; row > HeaderEndRow; row--)
        {
            if (worksheet.Row(row).IsHidden)
            {
                continue;
            }

            for (var column = 1; column <= LastImportedColumn; column++)
            {
                if (GetOptionalText(worksheet.Cell(row, column)) != null)
                {
                    return row;
                }
            }
        }

        return 0;
    }

    private static Dictionary<int, ComponentHeader> BuildComponentHeaders(
        IXLWorksheet worksheet)
    {
        var result = new Dictionary<int, ComponentHeader>();
        for (var column = FirstComponentColumn; column <= LastComponentColumn; column++)
        {
            var major = GetHeaderText(worksheet, 5, column);
            var context = GetHeaderText(worksheet, 6, column);
            var item = GetHeaderText(worksheet, 7, column);
            var details = DistinctNonBlank(
                GetHeaderText(worksheet, 8, column),
                GetHeaderText(worksheet, 9, column));

            if (major == null && context == null && item == null && details.Count == 0)
            {
                continue;
            }

            string componentGroup;
            string componentName;
            string? specification;

            if (major?.Contains("ĐÈN BÁO HIỆU", StringComparison.OrdinalIgnoreCase) == true)
            {
                componentGroup = major;
                componentName = item ?? context ?? major;
                specification = context != null
                    && !string.Equals(context, componentName, StringComparison.Ordinal)
                        ? context
                        : null;

                if (details.Count > 0)
                {
                    specification = JoinHeaderParts(specification, string.Join(" ", details));
                }
            }
            else
            {
                componentGroup = item ?? context ?? major
                    ?? throw new InvalidOperationException(
                        $"Component column {worksheet.Column(column).ColumnLetter()} has no usable group.");
                componentName = item ?? context ?? major ?? componentGroup;
                specification = details.Count == 0 ? null : string.Join(" ", details);
            }

            result[column] = new ComponentHeader(
                worksheet.Column(column).ColumnLetter(),
                EnsureLength(componentGroup, 100, "component group", null),
                EnsureLength(componentName, 255, "component name", null),
                specification == null
                    ? null
                    : EnsureLength(specification, 255, "component specification", null));
        }

        return result;
    }

    private static void ParseRouteBlock(
        IXLWorksheet worksheet,
        int summaryRow,
        int blockEnd,
        IReadOnlyDictionary<int, ComponentHeader> componentHeaders,
        ParsedWorkbook parsed)
    {
        var childRouteRows = Enumerable.Range(summaryRow + 1, blockEnd - summaryRow)
            .Where(row => !worksheet.Row(row).IsHidden)
            .Where(row => IsChildRouteRow(worksheet, row))
            .ToArray();

        string? currentRouteCode = null;
        if (childRouteRows.Length == 0)
        {
            var routeName = GetOptionalText(worksheet.Cell(summaryRow, 5));
            var routeCode = GetMeaningfulCode(worksheet.Cell(summaryRow, 16))
                ?? GetMeaningfulCode(worksheet.Cell(summaryRow, 14));

            if (routeName == null || routeCode == null)
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    summaryRow,
                    "ROUTE_UNRESOLVED",
                    "The summary block does not provide a reliable Route code/name; its rows were skipped."));
                parsed.Report.RowsSkipped += CountVisibleNamedRows(
                    worksheet,
                    summaryRow + 1,
                    blockEnd);
                return;
            }

            currentRouteCode = AddRoute(parsed, summaryRow, routeCode, routeName);
        }

        for (var row = summaryRow + 1; row <= blockEnd; row++)
        {
            if (worksheet.Row(row).IsHidden)
            {
                continue;
            }

            if (IsChildRouteRow(worksheet, row))
            {
                currentRouteCode = AddRoute(
                    parsed,
                    row,
                    GetOptionalText(worksheet.Cell(row, 16))!,
                    GetOptionalText(worksheet.Cell(row, 5))!);
                continue;
            }

            var assetName = GetOptionalText(worksheet.Cell(row, 5));
            if (assetName == null)
            {
                continue;
            }

            if (currentRouteCode == null)
            {
                parsed.Report.RowsSkipped++;
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "ASSET_WITHOUT_ROUTE",
                    "The row looks like an Asset but appears before a resolvable Route row."));
                continue;
            }

            ParseAssetRow(
                worksheet,
                row,
                currentRouteCode,
                assetName,
                componentHeaders,
                parsed);
        }
    }

    private static bool IsChildRouteRow(IXLWorksheet worksheet, int row)
    {
        return string.Equals(
                GetOptionalText(worksheet.Cell(row, 14)),
                "XX",
                StringComparison.OrdinalIgnoreCase)
            && GetOptionalText(worksheet.Cell(row, 5)) != null
            && GetOptionalText(worksheet.Cell(row, 16)) != null;
    }

    private static int CountVisibleNamedRows(
        IXLWorksheet worksheet,
        int startRow,
        int endRow)
    {
        var count = 0;
        for (var row = startRow; row <= endRow; row++)
        {
            if (!worksheet.Row(row).IsHidden
                && GetOptionalText(worksheet.Cell(row, 5)) != null)
            {
                count++;
            }
        }

        return count;
    }

    private static string AddRoute(
        ParsedWorkbook parsed,
        int row,
        string routeCode,
        string routeName)
    {
        routeCode = EnsureLength(routeCode.Trim(), 50, "RouteCode", row);
        routeName = EnsureLength(routeName.Trim(), 500, "RouteName", row);

        if (parsed.Routes.TryGetValue(routeCode, out var existing))
        {
            if (!string.Equals(existing.Name, routeName, StringComparison.Ordinal))
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "ROUTE_NAME_CONFLICT",
                    $"RouteCode '{routeCode}' was already mapped to '{existing.Name}'; "
                    + $"the later name '{routeName}' was not used."));
            }

            return routeCode;
        }

        parsed.Routes.Add(routeCode, new ParsedRoute(routeCode, routeName, row));
        return routeCode;
    }

    private static void ParseAssetRow(
        IXLWorksheet worksheet,
        int row,
        string routeCode,
        string assetName,
        IReadOnlyDictionary<int, ComponentHeader> componentHeaders,
        ParsedWorkbook parsed)
    {
        var sourceCode = GetOptionalText(worksheet.Cell(row, 16));
        sourceCode = ValidateOptionalLength(
            sourceCode,
            150,
            row,
            "SOURCE_CODE_TOO_LONG",
            "SourceCode",
            parsed.Report);

        if (sourceCode == null)
        {
            parsed.Report.Warnings.Add(new ExcelSeedWarning(
                row,
                "MISSING_SOURCE_CODE",
                $"Asset '{assetName}' has no SourceCode; a database-generated Asset.Id will be used."));
        }
        else if (sourceCode.Contains('+', StringComparison.Ordinal))
        {
            parsed.Report.Warnings.Add(new ExcelSeedWarning(
                row,
                "COMBINED_SOURCE_CODE",
                $"SourceCode '{sourceCode}' is combined and was preserved as supplied."));
        }

        if (GetOptionalText(worksheet.Cell(row, 2)) != null)
        {
            parsed.Report.Warnings.Add(new ExcelSeedWarning(
                row,
                "UNMAPPED_INSTALLATION_MARKER",
                "Column B contains an installation marker that has no field in Asset and was not imported."));
        }

        var components = ParseComponentQuantities(
            worksheet,
            row,
            componentHeaders,
            parsed);
        var assetTypeCode = InferAssetType(
            assetName,
            GetOptionalText(worksheet.Cell(row, 14)),
            components.Select(x => x.ColumnLetter).ToHashSet(StringComparer.OrdinalIgnoreCase));

        if (assetTypeCode == null)
        {
            parsed.Report.Warnings.Add(new ExcelSeedWarning(
                row,
                "ASSET_TYPE_UNRESOLVED",
                $"AssetType could not be inferred confidently for '{assetName}'; AssetTypeId will be null."));
        }
        else
        {
            AddAssetType(parsed, assetTypeCode);
        }

        if (components.Count == 0)
        {
            parsed.Report.Warnings.Add(new ExcelSeedWarning(
                row,
                "NO_COMPONENT_QUANTITY",
                $"Asset '{assetName}' has no positive component quantity and will have no AssetComponents."));
        }

        var gisChainage = MapChainage(
            GetOptionalText(worksheet.Cell(row, 6)),
            GetOptionalText(worksheet.Cell(row, 7)),
            row,
            "GIS",
            parsed.Report);
        var portcoastChainage = MapChainage(
            GetOptionalText(worksheet.Cell(row, 10)),
            GetOptionalText(worksheet.Cell(row, 11)),
            row,
            "Portcoast",
            parsed.Report);

        parsed.Assets.Add(new ParsedAsset(
            row,
            routeCode,
            assetTypeCode,
            sourceCode,
            assetName.Trim(),
            ValidateOptionalLength(
                GetOptionalText(worksheet.Cell(row, 14)),
                100,
                row,
                "MANAGEMENT_SYMBOL_TOO_LONG",
                "ManagementSymbol",
                parsed.Report),
            ValidateOptionalLength(
                GetOptionalText(worksheet.Cell(row, 15)),
                150,
                row,
                "QCVN_CODE_TOO_LONG",
                "QcvnCode",
                parsed.Report),
            gisChainage.Value,
            gisChainage.Bank,
            ParseCoordinate(worksheet.Cell(row, 8), row, "GisX", parsed.Report),
            ParseCoordinate(worksheet.Cell(row, 9), row, "GisY", parsed.Report),
            portcoastChainage.Value,
            portcoastChainage.Bank,
            ParseCoordinate(worksheet.Cell(row, 12), row, "PortcoastX", parsed.Report),
            ParseCoordinate(worksheet.Cell(row, 13), row, "PortcoastY", parsed.Report),
            GetOptionalText(worksheet.Cell(row, 57)),
            components));
    }

    private static List<ParsedComponentQuantity> ParseComponentQuantities(
        IXLWorksheet worksheet,
        int row,
        IReadOnlyDictionary<int, ComponentHeader> componentHeaders,
        ParsedWorkbook parsed)
    {
        var quantities = new Dictionary<ComponentKey, ParsedComponentQuantity>();
        for (var column = FirstComponentColumn; column <= LastComponentColumn; column++)
        {
            var cell = worksheet.Cell(row, column);
            var raw = GetOptionalText(cell);
            if (raw == null)
            {
                continue;
            }

            if (!TryParseDecimal(cell, raw, out var quantity))
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "INVALID_QUANTITY",
                    $"Invalid component quantity '{raw}' in column "
                    + $"{worksheet.Column(column).ColumnLetter()}; the value was skipped."));
                continue;
            }

            if (quantity == 0)
            {
                continue;
            }

            if (quantity < 0)
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "NON_POSITIVE_QUANTITY",
                    $"Component quantity '{raw}' in column "
                    + $"{worksheet.Column(column).ColumnLetter()} is not greater than zero and was skipped."));
                continue;
            }

            quantity = decimal.Round(quantity, 3, MidpointRounding.AwayFromZero);
            if (quantity <= 0 || quantity >= 1_000_000_000_000_000m)
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "QUANTITY_OUT_OF_RANGE",
                    $"Component quantity '{raw}' in column "
                    + $"{worksheet.Column(column).ColumnLetter()} cannot be represented as numeric(18,3) and was skipped."));
                continue;
            }

            if (!componentHeaders.TryGetValue(column, out var header))
            {
                throw new InvalidOperationException(
                    $"Row {row} has a positive quantity in column "
                    + $"{worksheet.Column(column).ColumnLetter()}, but its component header is missing.");
            }

            var key = new ComponentKey(header.ComponentName, header.Specification);
            if (!parsed.ComponentTypes.TryGetValue(key, out var existingHeader))
            {
                parsed.ComponentTypes.Add(key, header);
            }
            else if (!string.Equals(
                existingHeader.ComponentGroup,
                header.ComponentGroup,
                StringComparison.Ordinal))
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "COMPONENT_GROUP_CONFLICT",
                    $"Component '{header.ComponentName}' / '{header.Specification}' appears under "
                    + $"multiple groups; '{existingHeader.ComponentGroup}' was retained."));
            }

            if (quantities.TryGetValue(key, out var existingQuantity))
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    row,
                    "MERGED_COMPONENT_QUANTITY",
                    $"Component columns {existingQuantity.ColumnLetter} and {header.ColumnLetter} "
                    + $"map to the same ComponentType '{header.ComponentName}' / "
                    + $"'{header.Specification ?? "<none>"}'; their quantities were summed."));
                quantities[key] = existingQuantity with
                {
                    Quantity = existingQuantity.Quantity + quantity
                };
            }
            else
            {
                quantities.Add(
                    key,
                    new ParsedComponentQuantity(header.ColumnLetter, key, quantity));
            }
        }

        return quantities.Values.ToList();
    }

    private static string? InferAssetType(
        string assetName,
        string? managementSymbol,
        IReadOnlySet<string> componentColumns)
    {
        if (Contains(assetName, "Đèn Led khoang thông thuyền")
            || (componentColumns.Count > 0
                && componentColumns.All(x => string.Equals(x, "BD", StringComparison.OrdinalIgnoreCase))))
        {
            return NavigationLightTypeCode;
        }

        if (Contains(assetName, "Phao")
            || managementSymbol?.StartsWith("PH", StringComparison.OrdinalIgnoreCase) == true
            || componentColumns.Any(x => x is "AM" or "AN" or "AO" or "AP" or "BB"))
        {
            return BuoyTypeCode;
        }

        if (Contains(assetName, "Trụ đèn")
            || managementSymbol?.StartsWith("TĐ", StringComparison.OrdinalIgnoreCase) == true
            || componentColumns.Any(x => x is "AJ" or "AK" or "AZ" or "BA"))
        {
            return LightPoleTypeCode;
        }

        if (Contains(assetName, "trên cầu")
            || assetName.StartsWith("Cầu", StringComparison.OrdinalIgnoreCase)
            || string.Equals(managementSymbol, "TrC", StringComparison.OrdinalIgnoreCase)
            || string.Equals(managementSymbol, "C", StringComparison.OrdinalIgnoreCase)
            || string.Equals(managementSymbol, "CT", StringComparison.OrdinalIgnoreCase)
            || componentColumns.Any(IsBridgeComponentColumn))
        {
            return BridgeSignTypeCode;
        }

        if (Contains(assetName, "Báo hiệu")
            || !string.IsNullOrWhiteSpace(managementSymbol)
            || componentColumns.Any(IsShoreComponentColumn))
        {
            return ShoreSignTypeCode;
        }

        return null;
    }

    private static bool IsBridgeComponentColumn(string column)
    {
        var number = ColumnNumber(column);
        return number >= ColumnNumber("AQ") && number <= ColumnNumber("AX")
            || string.Equals(column, "BC", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsShoreComponentColumn(string column)
    {
        var number = ColumnNumber(column);
        return number >= ColumnNumber("Q") && number <= ColumnNumber("AL")
            || string.Equals(column, "AY", StringComparison.OrdinalIgnoreCase);
    }

    private static void AddAssetType(ParsedWorkbook parsed, string typeCode)
    {
        if (parsed.AssetTypes.ContainsKey(typeCode))
        {
            return;
        }

        var typeName = typeCode switch
        {
            ShoreSignTypeCode => "Báo hiệu trên bờ",
            BuoyTypeCode => "Phao",
            BridgeSignTypeCode => "Báo hiệu trên cầu",
            LightPoleTypeCode => "Trụ đèn",
            NavigationLightTypeCode => "Đèn báo hiệu",
            _ => throw new ArgumentOutOfRangeException(nameof(typeCode), typeCode, null)
        };

        parsed.AssetTypes.Add(typeCode, new ParsedAssetType(typeCode, typeName));
    }

    private static ChainageValue MapChainage(
        string? left,
        string? right,
        int row,
        string source,
        ExcelSeedReport report)
    {
        left = ValidateOptionalLength(
            left,
            100,
            row,
            $"{source.ToUpperInvariant()}_LEFT_CHAINAGE_TOO_LONG",
            $"{source} left chainage",
            report);
        right = ValidateOptionalLength(
            right,
            100,
            row,
            $"{source.ToUpperInvariant()}_RIGHT_CHAINAGE_TOO_LONG",
            $"{source} right chainage",
            report);

        if (left == null && right == null)
        {
            return new ChainageValue(null, null);
        }

        if (left != null && right == null)
        {
            return new ChainageValue(left, "Bờ trái");
        }

        if (left == null)
        {
            return new ChainageValue(right, "Bờ phải");
        }

        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return new ChainageValue(left, "Hai bờ");
        }

        var combined = $"Bờ trái: {left}; Bờ phải: {right}";
        if (combined.Length > 100)
        {
            report.Warnings.Add(new ExcelSeedWarning(
                row,
                $"{source.ToUpperInvariant()}_CHAINAGE_MAPPING_GAP",
                $"Both {source} bank chainages are populated and cannot fit in the single "
                + "Asset chainage field; neither value was imported."));
            return new ChainageValue(null, "Hai bờ");
        }

        report.Warnings.Add(new ExcelSeedWarning(
            row,
            $"{source.ToUpperInvariant()}_BOTH_BANKS",
            $"Both {source} bank chainages are populated with different values; "
            + "both were preserved in the single chainage field."));
        return new ChainageValue(combined, "Hai bờ");
    }

    private static decimal? ParseCoordinate(
        IXLCell cell,
        int row,
        string fieldName,
        ExcelSeedReport report)
    {
        var raw = GetOptionalText(cell);
        if (raw == null)
        {
            return null;
        }

        if (!TryParseDecimal(cell, raw, out var value))
        {
            report.Warnings.Add(new ExcelSeedWarning(
                row,
                "INVALID_COORDINATE",
                $"{fieldName} value '{raw}' is not numeric and was not imported."));
            return null;
        }

        value = decimal.Round(value, 6, MidpointRounding.AwayFromZero);
        if (Math.Abs(value) >= 1_000_000_000_000m)
        {
            report.Warnings.Add(new ExcelSeedWarning(
                row,
                "COORDINATE_OUT_OF_RANGE",
                $"{fieldName} value '{raw}' cannot be represented as numeric(18,6) and was not imported."));
            return null;
        }

        return value;
    }

    private static bool TryParseDecimal(IXLCell cell, string raw, out decimal value)
    {
        if (cell.TryGetValue(out value))
        {
            return true;
        }

        var normalized = raw
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(',', '.');
        return decimal.TryParse(
            normalized,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static void AddDuplicateSourceCodeWarnings(ParsedWorkbook parsed)
    {
        var firstRows = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var asset in parsed.Assets)
        {
            if (asset.SourceCode == null)
            {
                continue;
            }

            var key = asset.RouteCode + "\u001F" + asset.SourceCode;
            if (firstRows.TryGetValue(key, out var firstRow))
            {
                parsed.Report.Warnings.Add(new ExcelSeedWarning(
                    asset.RowNumber,
                    "DUPLICATE_SOURCE_CODE",
                    $"SourceCode '{asset.SourceCode}' duplicates row {firstRow} within Route "
                    + $"'{asset.RouteCode}'. Both Assets are preserved because SourceCode is not unique."));
            }
            else
            {
                firstRows.Add(key, asset.RowNumber);
            }
        }
    }

    private async Task ResetMasterDataAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning(
            "Development Excel reset requested. Only AssetComponents, Assets, "
            + "ComponentTypes, AssetTypes, and Routes will be deleted.");

        await _context.AssetComponents.ExecuteDeleteAsync(cancellationToken);
        await _context.Assets.ExecuteDeleteAsync(cancellationToken);
        await _context.ComponentTypes.ExecuteDeleteAsync(cancellationToken);
        await _context.AssetTypes.ExecuteDeleteAsync(cancellationToken);
        await _context.Routes.ExecuteDeleteAsync(cancellationToken);
        _context.ChangeTracker.Clear();
    }

    private async Task PersistAsync(
        ParsedWorkbook parsed,
        ExcelSeedReport report,
        CancellationToken cancellationToken)
    {
        var now = VietnamTime.Now;

        var routesByCode = (await _context.Routes.ToListAsync(cancellationToken))
            .ToDictionary(x => x.RouteCode, StringComparer.Ordinal);
        foreach (var parsedRoute in parsed.Routes.Values)
        {
            if (routesByCode.TryGetValue(parsedRoute.Code, out var existing))
            {
                var changed = Reactivate(existing);
                if (!string.Equals(existing.RouteName, parsedRoute.Name, StringComparison.Ordinal))
                {
                    existing.RouteName = parsedRoute.Name;
                    changed = true;
                }

                if (changed)
                {
                    existing.ModifiedDate = now;
                    report.RoutesUpdated++;
                }

                continue;
            }

            var route = new Route
            {
                Id = Guid.NewGuid(),
                RouteCode = parsedRoute.Code,
                RouteName = parsedRoute.Name,
                IsActive = true,
                IsDeleted = false,
                CreatedDate = now
            };
            routesByCode.Add(route.RouteCode, route);
            await _context.Routes.AddAsync(route, cancellationToken);
            report.RoutesCreated++;
        }

        var assetTypesByCode = (await _context.AssetTypes
                .Where(x => x.TypeCode != null)
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.TypeCode!, StringComparer.Ordinal);
        foreach (var parsedType in parsed.AssetTypes.Values)
        {
            if (assetTypesByCode.TryGetValue(parsedType.Code, out var existing))
            {
                var changed = Reactivate(existing);
                if (!string.Equals(existing.TypeName, parsedType.Name, StringComparison.Ordinal))
                {
                    existing.TypeName = parsedType.Name;
                    changed = true;
                }

                if (changed)
                {
                    existing.ModifiedDate = now;
                    report.AssetTypesUpdated++;
                }

                continue;
            }

            var assetType = new AssetType
            {
                Id = Guid.NewGuid(),
                TypeCode = parsedType.Code,
                TypeName = parsedType.Name,
                IsActive = true,
                IsDeleted = false,
                CreatedDate = now
            };
            assetTypesByCode.Add(assetType.TypeCode, assetType);
            await _context.AssetTypes.AddAsync(assetType, cancellationToken);
            report.AssetTypesCreated++;
        }

        var componentTypesByKey = (await _context.ComponentTypes
                .ToListAsync(cancellationToken))
            .ToDictionary(
                x => new ComponentKey(x.ComponentName, x.Specification));
        foreach (var entry in parsed.ComponentTypes)
        {
            if (componentTypesByKey.TryGetValue(entry.Key, out var existing))
            {
                var changed = Reactivate(existing);
                if (!string.Equals(
                    existing.ComponentGroup,
                    entry.Value.ComponentGroup,
                    StringComparison.Ordinal))
                {
                    existing.ComponentGroup = entry.Value.ComponentGroup;
                    changed = true;
                }

                if (changed)
                {
                    existing.ModifiedDate = now;
                    report.ComponentTypesUpdated++;
                }

                continue;
            }

            var componentType = new ComponentType
            {
                Id = Guid.NewGuid(),
                ComponentGroup = entry.Value.ComponentGroup,
                ComponentName = entry.Value.ComponentName,
                Specification = entry.Value.Specification,
                DefaultUnit = null,
                IsActive = true,
                IsDeleted = false,
                CreatedDate = now
            };
            componentTypesByKey.Add(entry.Key, componentType);
            await _context.ComponentTypes.AddAsync(componentType, cancellationToken);
            report.ComponentTypesCreated++;
        }

        var assetsByRow = new Dictionary<int, Asset>();
        foreach (var parsedAsset in parsed.Assets)
        {
            var asset = new Asset
            {
                Id = Guid.NewGuid(),
                RouteId = routesByCode[parsedAsset.RouteCode].Id,
                AssetTypeId = parsedAsset.AssetTypeCode == null
                    ? null
                    : assetTypesByCode[parsedAsset.AssetTypeCode].Id,
                SourceCode = parsedAsset.SourceCode,
                AssetName = parsedAsset.AssetName,
                ManagementSymbol = parsedAsset.ManagementSymbol,
                QcvnCode = parsedAsset.QcvnCode,
                GisChainage = parsedAsset.GisChainage,
                GisBank = parsedAsset.GisBank,
                GisX = parsedAsset.GisX,
                GisY = parsedAsset.GisY,
                PortcoastChainage = parsedAsset.PortcoastChainage,
                PortcoastBank = parsedAsset.PortcoastBank,
                PortcoastX = parsedAsset.PortcoastX,
                PortcoastY = parsedAsset.PortcoastY,
                Note = parsedAsset.Note,
                IsActive = true,
                IsDeleted = false,
                CreatedDate = now
            };
            assetsByRow.Add(parsedAsset.RowNumber, asset);
            await _context.Assets.AddAsync(asset, cancellationToken);
        }

        report.AssetsCreated = assetsByRow.Count;

        var assetComponents = new List<AssetComponent>();
        foreach (var parsedAsset in parsed.Assets)
        {
            foreach (var component in parsedAsset.Components)
            {
                assetComponents.Add(new AssetComponent
                {
                    Id = Guid.NewGuid(),
                    AssetId = assetsByRow[parsedAsset.RowNumber].Id,
                    ComponentTypeId = componentTypesByKey[component.Key].Id,
                    Quantity = component.Quantity,
                    Note = null,
                    IsDeleted = false,
                    CreatedDate = now
                });
            }
        }

        await _context.AssetComponents.AddRangeAsync(assetComponents, cancellationToken);
        report.AssetComponentsCreated = assetComponents.Count;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static bool Reactivate(Base entity)
    {
        var changed = entity.IsDeleted;
        entity.IsDeleted = false;

        switch (entity)
        {
            case Route route:
                changed |= !route.IsActive;
                route.IsActive = true;
                break;
            case AssetType assetType:
                changed |= !assetType.IsActive;
                assetType.IsActive = true;
                break;
            case ComponentType componentType:
                changed |= !componentType.IsActive;
                componentType.IsActive = true;
                break;
        }

        return changed;
    }

    private static string? GetHeaderText(
        IXLWorksheet worksheet,
        int row,
        int column)
    {
        var direct = NormalizeHeader(GetOptionalText(worksheet.Cell(row, column)));
        if (direct != null)
        {
            return direct;
        }

        var mergedRange = worksheet.MergedRanges.FirstOrDefault(range =>
            range.RangeAddress.FirstAddress.RowNumber <= row
            && range.RangeAddress.LastAddress.RowNumber >= row
            && range.RangeAddress.FirstAddress.ColumnNumber <= column
            && range.RangeAddress.LastAddress.ColumnNumber >= column);

        return mergedRange == null
            ? null
            : NormalizeHeader(GetOptionalText(mergedRange.FirstCell()));
    }

    private static string? GetOptionalText(IXLCell cell)
    {
        if (cell.IsEmpty(XLCellsUsedOptions.Contents))
        {
            return null;
        }

        string value;
        try
        {
            value = cell.GetFormattedString(CultureInfo.InvariantCulture);
        }
        catch
        {
            value = cell.Value.ToString(CultureInfo.InvariantCulture);
        }

        value = value.Trim();
        return string.IsNullOrWhiteSpace(value)
            || string.Equals(value, "NULL", StringComparison.OrdinalIgnoreCase)
                ? null
                : value;
    }

    private static string? GetMeaningfulCode(IXLCell cell)
    {
        var value = GetOptionalText(cell);
        return string.Equals(value, "0", StringComparison.Ordinal)
            || string.Equals(value, "-", StringComparison.Ordinal)
            ? null
            : value;
    }

    private static string? NormalizeHeader(string? value)
    {
        return value == null ? null : WhitespaceRegex.Replace(value, " ").Trim();
    }

    private static List<string> DistinctNonBlank(params string?[] values)
    {
        var result = new List<string>();
        foreach (var value in values)
        {
            if (value != null
                && !result.Contains(value, StringComparer.Ordinal))
            {
                result.Add(value);
            }
        }

        return result;
    }

    private static string JoinHeaderParts(string? first, string second)
    {
        return first == null ? second : first + " " + second;
    }

    private static string EnsureLength(
        string value,
        int maxLength,
        string fieldName,
        int? row)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        throw new InvalidOperationException(
            $"{(row.HasValue ? $"Row {row}: " : string.Empty)}{fieldName} exceeds "
            + $"the database limit of {maxLength} characters.");
    }

    private static string? ValidateOptionalLength(
        string? value,
        int maxLength,
        int row,
        string warningCode,
        string fieldName,
        ExcelSeedReport report)
    {
        if (value == null || value.Length <= maxLength)
        {
            return value;
        }

        report.Warnings.Add(new ExcelSeedWarning(
            row,
            warningCode,
            $"{fieldName} exceeds {maxLength} characters and was not imported."));
        return null;
    }

    private static bool Contains(string value, string expected)
    {
        return value.Contains(expected, StringComparison.OrdinalIgnoreCase);
    }

    private static int ColumnNumber(string letters)
    {
        var result = 0;
        foreach (var character in letters.ToUpperInvariant())
        {
            result = result * 26 + character - 'A' + 1;
        }

        return result;
    }

    private sealed class ParsedWorkbook
    {
        public ParsedWorkbook(ExcelSeedReport report)
        {
            Report = report;
        }

        public ExcelSeedReport Report { get; }
        public Dictionary<string, ParsedRoute> Routes { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, ParsedAssetType> AssetTypes { get; } = new(StringComparer.Ordinal);
        public Dictionary<ComponentKey, ComponentHeader> ComponentTypes { get; } = new();
        public List<ParsedAsset> Assets { get; } = new();
    }

    private sealed record ParsedRoute(string Code, string Name, int RowNumber);
    private sealed record ParsedAssetType(string Code, string Name);
    private sealed record ComponentKey(string ComponentName, string? Specification);
    private sealed record ComponentHeader(
        string ColumnLetter,
        string ComponentGroup,
        string ComponentName,
        string? Specification);
    private sealed record ParsedComponentQuantity(
        string ColumnLetter,
        ComponentKey Key,
        decimal Quantity);
    private sealed record ChainageValue(string? Value, string? Bank);
    private sealed record ParsedAsset(
        int RowNumber,
        string RouteCode,
        string? AssetTypeCode,
        string? SourceCode,
        string AssetName,
        string? ManagementSymbol,
        string? QcvnCode,
        string? GisChainage,
        string? GisBank,
        decimal? GisX,
        decimal? GisY,
        string? PortcoastChainage,
        string? PortcoastBank,
        decimal? PortcoastX,
        decimal? PortcoastY,
        string? Note,
        List<ParsedComponentQuantity> Components);
}

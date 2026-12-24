using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using Application.Common;
using Application.Interface;
using Application.Request.RepairReport;
using Application.Response.RepairReport;
using ClosedXML.Excel;

namespace Infrastructure.Services;

public class RepairReportWorkbookWriter : IRepairReportWorkbookWriter
{
    public byte[] Write(RepairReportQueryRequest request, RepairReportExportData data, Guid? ownerId)
    {
        if (data.Details.Count > 1_048_575 || (long)data.Routes.Count + data.Summary.QuantityByUnit.Count + 20 > 1_048_576)
            throw new ReportExportException("Too many rows for one Excel sheet. Narrow the report filters.");
        using var workbook = new XLWorkbook();
        var summary = workbook.AddWorksheet("TONG HOP");
        var details = workbook.AddWorksheet("CHI TIET");
        var decimals = new Dictionary<int, Dictionary<string, string>> { [1] = new(), [2] = new() };

        // ClosedXML stores numeric values internally as double. Write styled numeric
        // placeholders, then serialize original decimal literals directly into XLSX XML.
        // No financial value passes through float/double, even for values > 2^53.
        void Number(IXLWorksheet sheet, int row, int column, decimal value, bool quantity = false)
        {
            var cell = sheet.Cell(row, column);
            cell.Value = 0;
            cell.Style.NumberFormat.Format = quantity ? "#,##0.###" : "#,##0.00";
            decimals[sheet.Position][cell.Address.ToStringRelative()] = value.ToString(CultureInfo.InvariantCulture);
        }

        Text(summary, 1, 1, "BÁO CÁO TỔNG HỢP SỬA CHỮA");
        summary.Range(1, 1, 1, 6).Merge().Style.Font.SetBold().Font.SetFontSize(16);
        Text(summary, 2, 1, "Năm"); Text(summary, 2, 2, request.Year?.ToString() ?? "Tất cả năm");
        Text(summary, 3, 1, "Quý"); Text(summary, 3, 2, request.Quarter.HasValue ? Quarter(request.Quarter.Value) : "Tất cả quý");
        Text(summary, 4, 1, "Tuyến");
        Text(summary, 4, 2, request.RouteId.HasValue
            ? data.Routes.FirstOrDefault() is { } selectedRoute ? $"{selectedRoute.RouteCode} - {selectedRoute.RouteName}" : request.RouteId.Value.ToString()
            : "Tất cả tuyến trong phạm vi quyền truy cập");
        Text(summary, 5, 1, "Phạm vi quyền");
        Text(summary, 5, 2, ownerId.HasValue ? $"Bản ghi của tài khoản {ownerId}" : "Toàn hệ thống (ADMIN)");
        Text(summary, 6, 1, "Bộ lọc bổ sung");
        Text(summary, 6, 2, string.Join("; ", new[]
        {
            request.PeriodId.HasValue ? $"PeriodId={request.PeriodId}" : null,
            request.AssetId.HasValue ? $"AssetId={request.AssetId}" : null,
            request.RepairActionId.HasValue ? $"RepairActionId={request.RepairActionId}" : null,
            request.ComponentTypeId.HasValue ? $"ComponentTypeId={request.ComponentTypeId}" : null,
            request.DocumentId.HasValue ? $"DocumentId={request.DocumentId}" : null,
            string.IsNullOrWhiteSpace(request.Search) ? null : $"Search={request.Search.Trim()}"
        }.Where(x => x != null)));
        Text(summary, 8, 1, "Tổng số tuyến đã sửa"); summary.Cell(8, 2).Value = data.Summary.TotalRoutes;
        Text(summary, 9, 1, "Tổng số báo hiệu / đối tượng đã sửa"); summary.Cell(9, 2).Value = data.Summary.TotalAssets;
        Text(summary, 10, 1, "Tổng số ghi nhận sửa chữa"); summary.Cell(10, 2).Value = data.Summary.TotalRecords;
        Text(summary, 11, 1, "Tổng chi phí"); Number(summary, 11, 2, data.Summary.TotalAmount);
        Text(summary, 14, 1, "KHỐI LƯỢNG THEO ĐƠN VỊ");
        Header(summary, 15, "Đơn vị", "Khối lượng");
        var row = 16;
        foreach (var unit in data.Summary.QuantityByUnit)
        {
            Text(summary, row, 1, unit.Unit); Number(summary, row++, 2, unit.Quantity, true);
        }
        row += 2;
        Text(summary, row++, 1, "TỔNG HỢP THEO TUYẾN");
        var routeHeader = row;
        Header(summary, row++, "STT", "Mã tuyến", "Tên tuyến", "Số báo hiệu / đối tượng đã sửa", "Số ghi nhận", "Tổng chi phí");
        var index = 0;
        foreach (var route in data.Routes)
        {
            summary.Cell(row, 1).Value = ++index;
            Text(summary, row, 2, route.RouteCode); Text(summary, row, 3, route.RouteName);
            summary.Cell(row, 4).Value = route.TotalAssets;
            summary.Cell(row, 5).Value = route.TotalRecords;
            Number(summary, row++, 6, route.TotalAmount);
        }
        Text(summary, row, 1, "TỔNG CỘNG");
        summary.Cell(row, 4).Value = data.Summary.TotalAssets;
        summary.Cell(row, 5).Value = data.Summary.TotalRecords;
        Number(summary, row, 6, data.Summary.TotalAmount);
        summary.Row(row).Style.Font.Bold = true;
        summary.Range(routeHeader, 1, row, 6).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        summary.Range(routeHeader, 1, row, 6).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        summary.Columns(1, 6).Width = 24;
        summary.Column(1).Width = 40; summary.Column(2).Width = 44; summary.Column(3).Width = 40;
        summary.Range(1, 1, row, 6).Style.Alignment.WrapText = true;
        summary.SheetView.FreezeRows(1);

        Header(details, 1, "STT", "Năm", "Quý", "Mã tuyến", "Tên tuyến", "Mã báo hiệu", "Tên báo hiệu",
            "Thành phần", "Quy cách thành phần", "Nguyên nhân hư hỏng", "Nội dung sửa chữa", "Khối lượng",
            "Đơn vị", "Đơn giá", "Thành tiền", "Số văn bản", "Tên văn bản", "Người ghi nhận", "Ngày ghi nhận", "Ghi chú");
        row = 2;
        var vietnamZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        foreach (var item in data.Details)
        {
            details.Cell(row, 1).Value = row - 1; details.Cell(row, 2).Value = item.Year;
            Text(details, row, 3, Quarter(item.Quarter));
            Text(details, row, 4, item.RouteCode); Text(details, row, 5, item.RouteName);
            Text(details, row, 6, item.AssetSourceCode); Text(details, row, 7, item.AssetName);
            Text(details, row, 8, item.ComponentName); Text(details, row, 9, item.ComponentSpecification);
            Text(details, row, 10, item.Cause); Text(details, row, 11, item.RepairActionName);
            Number(details, row, 12, item.Quantity, true); Text(details, row, 13, item.Unit);
            Number(details, row, 14, item.UnitPriceSnapshot); Number(details, row, 15, item.AmountSnapshot);
            Text(details, row, 16, item.DocumentNumber); Text(details, row, 17, item.DocumentName);
            Text(details, row, 18, item.CreatedByName);
            if (item.CreatedDate.HasValue)
            {
                var date = item.CreatedDate.Value;
                details.Cell(row, 19).Value = date.Kind == DateTimeKind.Utc ? TimeZoneInfo.ConvertTimeFromUtc(date, vietnamZone) : date;
                details.Cell(row, 19).Style.NumberFormat.Format = "dd/mm/yyyy hh:mm:ss";
            }
            Text(details, row, 20, item.Note);
            row++;
        }
        details.Columns(1, 20).Width = 22;
        details.Column(1).Width = 8; details.Column(2).Width = 10; details.Column(3).Width = 10;
        details.Columns(7, 11).Width = 32; details.Column(20).Width = 40;
        details.Range(1, 1, row - 1, 20).Style.Alignment.WrapText = true;
        details.Range(1, 1, row - 1, 20).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        details.Range(1, 1, row - 1, 20).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        details.Range(1, 1, row - 1, 20).SetAutoFilter();
        details.SheetView.FreezeRows(1);
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        WriteExactDecimals(output, decimals);
        return output.ToArray();
    }

    private static string Quarter(int quarter) => quarter switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => quarter.ToString() };

    private static void Text(IXLWorksheet sheet, int row, int column, string? value)
    {
        if (value == null) return;
        if (value.Length > 32767)
            throw new ReportExportException("A report text exceeds Excel's 32767-character cell limit. Narrow the filters or shorten that record's text.");
        // Explicit string value, never FormulaA1: user-entered text cannot become a formula.
        sheet.Cell(row, column).Value = value;
    }

    private static void Header(IXLWorksheet sheet, int row, params string[] labels)
    {
        for (var column = 0; column < labels.Length; column++) Text(sheet, row, column + 1, labels[column]);
        var range = sheet.Range(row, 1, row, labels.Length);
        range.Style.Font.Bold = true;
        range.Style.Alignment.WrapText = true;
        range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        sheet.Row(row).Height = 36;
    }

    private static void WriteExactDecimals(Stream output, Dictionary<int, Dictionary<string, string>> values)
    {
        output.Position = 0;
        using var archive = new ZipArchive(output, ZipArchiveMode.Update, leaveOpen: true);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        foreach (var (position, cells) in values)
        {
            var entry = archive.GetEntry($"xl/worksheets/sheet{position}.xml")!;
            XDocument document;
            using (var stream = entry.Open()) document = XDocument.Load(stream);
            foreach (var cell in document.Descendants(ns + "c"))
            {
                if (!cells.TryGetValue((string?)cell.Attribute("r") ?? "", out var value)) continue;
                cell.SetAttributeValue("t", "n");
                cell.SetElementValue(ns + "v", value);
            }
            using var destination = entry.Open();
            destination.SetLength(0);
            document.Save(destination);
        }
    }
}

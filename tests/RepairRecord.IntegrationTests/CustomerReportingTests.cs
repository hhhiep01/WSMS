using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Application.Request.RepairReport;
using Application.Response.RepairReport;
using ClosedXML.Excel;
using Domain.Entity;
using Infrastructure;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

internal static class CustomerReportingTests
{
    public static async Task RunAsync()
    {
        var connection = Environment.GetEnvironmentVariable("REPAIR_TEST_CONNECTION")!;
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options);
        if (Environment.GetEnvironmentVariable("REPAIR_TEST_MIGRATE") == "1")
        {
            await VerifyMigrationAsync(db);
            return;
        }
        using var http = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("REPAIR_TEST_URL") ?? "http://localhost:5141"), Timeout = TimeSpan.FromSeconds(60) };
        var checks = 0;
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
        async Task<JsonNode?> Send(string method, string path, string? token = null, object? body = null, int status = 200)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null) request.Content = JsonContent.Create(body);
            using var response = await http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            Check((int)response.StatusCode == status, $"{method} {path}: expected {status}, got {(int)response.StatusCode}: {text}");
            return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
        }
        async Task<string> Login(string email, string password) => (await Send("POST", "/api/Auth/login", body: new { userEmail = email, password }))!["result"]!["token"]!.GetValue<string>();
        var adminEmail = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_EMAIL")!;
        var admin = await Login(adminEmail, Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_PASSWORD")!);
        var adminId = await db.Users.Where(x => x.Email == adminEmail).Select(x => x.Id).SingleAsync();
        var tag = "customer-" + Guid.NewGuid().ToString("N");
        var users = new List<Guid>();
        var causes = new List<Guid>();
        var routes = Enumerable.Range(0, 3).Select(i => new Route { Id = Guid.NewGuid(), RouteCode = tag + i, RouteName = "Route " + i }).ToArray();
        var assets = routes.Select((r, i) => new Asset { Id = Guid.NewGuid(), RouteId = r.Id, AssetName = "Asset " + i, SourceCode = i == 0 ? tag : null }).ToArray();
        var years = await db.MaintenancePeriods.Select(x => x.Year).Distinct().ToListAsync();
        var year = Enumerable.Range(7000, 2000).First(x => !years.Contains(x));
        var period = new MaintenancePeriod { Id = Guid.NewGuid(), Year = year, Quarter = 3, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var otherPeriod = new MaintenancePeriod { Id = Guid.NewGuid(), Year = year, Quarter = 4, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var action = new RepairAction { Id = Guid.NewGuid(), ActionCode = tag, ActionName = "Repair " + tag };
        var price = new PriceItem { Id = Guid.NewGuid(), RepairActionId = action.Id, Year = year, Unit = "m²", UnitPrice = 100 };
        var component = new ComponentType { Id = Guid.NewGuid(), ComponentName = "Component " + tag, Specification = "1m x 2m" };
        var membership = new AssetComponent { Id = Guid.NewGuid(), AssetId = assets[0].Id, ComponentTypeId = component.Id, Quantity = 1 };
        var document = new Document { Id = Guid.NewGuid(), DocumentName = "Document " + tag, DocumentNumber = tag, CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var seeded = false;
        try
        {
            async Task<string> Register(string suffix)
            {
                var email = tag + suffix + "@example.test";
                var password = Guid.NewGuid().ToString("N") + "!Aa1";
                users.Add((await Send("POST", "/api/Auth/register", body: new { email, password, confirmPassword = password, fullName = tag + suffix }))!["result"]!["id"]!.GetValue<Guid>());
                return await Login(email, password);
            }
            var userA = await Register("A"); var userB = await Register("B"); var emptyUser = await Register("Empty");
            db.AddRange(routes); db.AddRange(assets); db.AddRange(period, otherPeriod, action, price, component, membership, document);
            await db.SaveChangesAsync(); seeded = true; db.ChangeTracker.Clear();
            const string causeRoot = "/api/damage-causes";
            await Send("GET", causeRoot, status: 401);
            await Send("POST", causeRoot, userA, new { causeName = tag }, 403);
            await Send("POST", causeRoot, admin, new { causeCode = " " + tag + " ", causeName = "  Cong, nghiêng báo hiệu  " });
            var causeId = await db.DamageCauses.Where(x => x.CauseCode == tag).Select(x => x.Id).SingleAsync(); causes.Add(causeId);
            var cause = (await Send("GET", causeRoot + "/" + causeId, userA))!["result"]!;
            Check(cause["causeName"]!.GetValue<string>() == "Cong, nghiêng báo hiệu" && cause["isActive"]!.GetValue<bool>(), "Cause trim/default failed");
            await Send("POST", causeRoot, admin, new { causeCode = tag, causeName = "Duplicate" }, 400);
            await Send("POST", causeRoot, admin, new { causeName = "  " }, 400);
            await Send("POST", causeRoot, admin, new { causeCode = new string('x', 101), causeName = tag }, 400);
            for (var i = 0; i < 2; i++)
            {
                var name = tag + " optional " + i;
                await Send("POST", causeRoot, admin, new { causeCode = "  ", causeName = name });
                causes.Add(await db.DamageCauses.Where(x => x.CauseName == name).Select(x => x.Id).SingleAsync());
            }
            await Send("PUT", causeRoot + "/" + causes[1], admin, new { causeCode = tag, causeName = "Duplicate" }, 400);
            await Send("PUT", causeRoot + "/" + causeId, userA, new { causeName = "Forbidden" }, 403);
            await Send("DELETE", causeRoot + "/" + causeId, userA, status: 403);
            var list = (await Send("GET", causeRoot + "?Search=" + tag + "&PageSize=1", admin))!["result"]!;
            Check(list["totalCount"]!.GetValue<int>() == 3 && list["items"]!.AsArray().Count == 1, "Cause search/paging failed");
            await Send("GET", causeRoot + "?PageSize=101", userA, status: 400);

            Dictionary<string, object?> Body(int asset, decimal quantity, Guid? selectedCause = null, string? custom = "Custom cause", Guid? periodId = null) => new()
            {
                ["periodId"] = periodId ?? period.Id, ["assetId"] = assets[asset].Id,
                ["repairActionId"] = action.Id, ["quantity"] = quantity, ["damageCauseId"] = selectedCause,
                ["cause"] = custom, ["note"] = "=1+1"
            };
            async Task<Guid> Create(string token, Dictionary<string, object?> body) =>
                (await Send("POST", "/api/repair-records", token, body))!["result"]!["id"]!.GetValue<Guid>();
            var firstBody = Body(0, .5m, causeId, "Conflicting frontend text");
            firstBody["componentTypeId"] = component.Id; firstBody["documentId"] = document.Id;
            var firstId = await Create(userA, firstBody);
            await Create(userA, Body(0, .5m));
            await Create(userA, Body(1, .5m));
            await Create(userB, Body(1, .75m, custom: "B-exclusive"));
            await Create(userB, Body(1, .75m, custom: "B-exclusive"));
            await Create(userB, Body(2, 3m, custom: "B-exclusive"));
            var first = (await Send("GET", "/api/repair-records/" + firstId, userA))!["result"]!;
            Check(first["damageCauseId"]!.GetValue<Guid>() == causeId && first["cause"]!.GetValue<string>() == "Cong, nghiêng báo hiệu", "Selected snapshot/FE spoof protection failed");
            await Send("PUT", causeRoot + "/" + causeId, admin, new { causeCode = tag, causeName = "Cong nghiêng báo hiệu", isActive = true });
            first = (await Send("GET", "/api/repair-records/" + firstId, userA))!["result"]!;
            Check(first["cause"]!.GetValue<string>() == "Cong, nghiêng báo hiệu" && first["damageCauseName"]!.GetValue<string>() == "Cong nghiêng báo hiệu", "Master rename rewrote historical Cause");
            await Send("POST", "/api/repair-records", userA, Body(0, 1, Guid.NewGuid()), 400);
            await Send("POST", "/api/repair-records", userA, Body(0, 1, Guid.Empty), 400);
            await Send("POST", "/api/repair-records", userA, Body(0, 1, custom: "  "), 400);
            await Send("PUT", "/api/repair-records/" + firstId, userA, Body(0, 1, custom: null), 400);
            await Send("DELETE", causeRoot + "/" + causeId, admin);
            await Send("GET", causeRoot + "/" + causeId, userA, status: 404);
            await Send("GET", causeRoot + "/" + causeId, admin);
            Check((await Send("GET", causeRoot + "?Search=" + tag + "&IsActive=false", userA))!["result"]!["totalCount"]!.GetValue<int>() == 0, "Inactive cause leaked into USER lookup");
            Check((await Send("GET", causeRoot + "?Search=" + tag + "&IsActive=false", admin))!["result"]!["totalCount"]!.GetValue<int>() == 1, "Admin inactive filter failed");
            await Send("POST", "/api/repair-records", userA, Body(0, 1, causeId), 400);
            await Send("PUT", "/api/repair-records/" + firstId, userA, firstBody, 400);
            await Send("PUT", causeRoot + "/" + causeId, admin, new { causeCode = tag, causeName = "Cong nghiêng báo hiệu", isActive = true });
            var editId = await Create(userA, Body(0, 1, causeId, periodId: otherPeriod.Id));
            await Send("PUT", "/api/repair-records/" + editId, userA, Body(0, 1, custom: "  Custom updated  ", periodId: otherPeriod.Id));
            var edited = (await Send("GET", "/api/repair-records/" + editId, userA))!["result"]!;
            Check(edited["damageCauseId"] == null && edited["cause"]!.GetValue<string>() == "Custom updated", "Switch to custom failed");
            await Send("PUT", "/api/repair-records/" + editId, userA, Body(0, 1, causeId, periodId: otherPeriod.Id));
            Check((await Send("GET", "/api/repair-records/" + editId, userA))!["result"]!["cause"]!.GetValue<string>() == "Cong nghiêng báo hiệu", "Update selected cause failed");
            await Send("DELETE", "/api/repair-records/" + editId, userA);

            // Legacy NULL Cause remains readable. New requests alone enforce required cause.
            var legacy = new RepairRecord { Id = Guid.NewGuid(), PeriodId = otherPeriod.Id, AssetId = assets[0].Id, RepairActionId = action.Id,
                Quantity = 1, Unit = "item", UnitPriceSnapshot = 0, AmountSnapshot = 0, CreatedBy = users[0], CreatedDate = DateTime.UtcNow };
            db.Add(legacy); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            Check((await Send("GET", "/api/repair-records/" + legacy.Id, userA))!["result"]!["cause"] == null, "Legacy NULL cause changed");
            await Send("PUT", $"/api/price-items/{price.Id}", admin, new { repairActionId = action.Id, year, unit = "m²", unitPrice = 120000 });
            var snapshotId = await Create(userA, Body(0, 2, custom: "Price snapshot", periodId: otherPeriod.Id));
            await Send("PUT", $"/api/price-items/{price.Id}", admin, new { repairActionId = action.Id, year, unit = "changed", unitPrice = 130000 });
            const string reportRoot = "/api/repair-records/report/";
            async Task<JsonNode> Report(string endpoint, string filter, string token) =>
                (await Send("GET", reportRoot + endpoint + "?" + filter, token))!["result"]!;
            var scope = $"Year={year}&Quarter=3";
            var all = await Report("summary", scope, admin);
            Check(all["totalRoutes"]!.GetValue<int>() == 3 && all["totalRecords"]!.GetValue<int>() == 6 && all["totalAmount"]!.GetValue<decimal>() == 600, "All-route 3/6/600 summary failed");
            var single = await Report("summary", scope + "&RouteId=" + routes[1].Id, admin);
            Check(single["totalRoutes"]!.GetValue<int>() == 1 && single["totalRecords"]!.GetValue<int>() == 3 && single["totalAmount"]!.GetValue<decimal>() == 200, "Single-route 1/3/200 summary failed");

            async Task VerifyExport(string token, string filter)
            {
                var s = await Report("summary", filter, token);
                var d = await Report("details", filter + "&PageSize=100", token);
                var r = (await Report("by-route", filter, token)).AsArray();
                using var request = new HttpRequestMessage(HttpMethod.Get, reportRoot + "export?" + filter + "&PageNumber=999&PageSize=1");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await http.SendAsync(request);
                Check(response.IsSuccessStatusCode, "Export HTTP failed: " + (response.IsSuccessStatusCode ? "" : await response.Content.ReadAsStringAsync()));
                Check(response.Content.Headers.ContentType?.MediaType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "XLSX MIME mismatch");
                Check((response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName)?.Trim('"').EndsWith(".xlsx") == true, "Export filename missing");
                using var stream = new MemoryStream(await response.Content.ReadAsByteArrayAsync());
                using var book = new XLWorkbook(stream);
                Check(book.Worksheets.Count == 2 && book.Worksheets.Contains("TONG HOP") && book.Worksheets.Contains("CHI TIET"), "Workbook sheets missing");
                var sh = book.Worksheet("TONG HOP"); var dt = book.Worksheet("CHI TIET");
                Check(sh.Cell(8, 2).GetValue<int>() == s["totalRoutes"]!.GetValue<int>() && sh.Cell(9, 2).GetValue<int>() == s["totalAssets"]!.GetValue<int>()
                    && sh.Cell(10, 2).GetValue<int>() == s["totalRecords"]!.GetValue<int>() && sh.Cell(11, 2).GetValue<decimal>() == s["totalAmount"]!.GetValue<decimal>(), "Excel/API summary mismatch");
                var units = s["quantityByUnit"]!.AsArray();
                for (var i = 0; i < units.Count; i++)
                    Check(sh.Cell(16 + i, 1).GetString() == units[i]!["unit"]!.GetValue<string>() && sh.Cell(16 + i, 2).GetValue<decimal>() == units[i]!["quantity"]!.GetValue<decimal>(), "Excel unit totals mismatch");
                for (var i = 0; i < r.Count; i++)
                {
                    var rr = 20 + units.Count + i;
                    Check(sh.Cell(rr, 2).GetString() == r[i]!["routeCode"]!.GetValue<string>() && sh.Cell(rr, 4).GetValue<int>() == r[i]!["totalAssets"]!.GetValue<int>()
                        && sh.Cell(rr, 5).GetValue<int>() == r[i]!["totalRecords"]!.GetValue<int>() && sh.Cell(rr, 6).GetValue<decimal>() == r[i]!["totalAmount"]!.GetValue<decimal>(), "Excel route totals mismatch");
                }
                var items = d["items"]!.AsArray();
                var totalRow = 20 + units.Count + r.Count;
                Check(sh.Cell(totalRow, 4).GetValue<int>() == s["totalAssets"]!.GetValue<int>()
                    && sh.Cell(totalRow, 5).GetValue<int>() == s["totalRecords"]!.GetValue<int>()
                    && sh.Cell(totalRow, 6).GetValue<decimal>() == s["totalAmount"]!.GetValue<decimal>(), "Excel grand total differs from summary");
                Check(dt.LastRowUsed()!.RowNumber() - 1 == d["totalCount"]!.GetValue<int>(), "Export was paginated or leaked rows");
                Check(s["totalRoutes"]!.GetValue<int>() == r.Count && s["totalRecords"]!.GetValue<int>() == items.Count
                    && r.Sum(x => x!["totalAmount"]!.GetValue<decimal>()) == s["totalAmount"]!.GetValue<decimal>(), "Three endpoints inconsistent");
                for (var i = 0; i < items.Count; i++)
                {
                    var item = items[i]!; var rr = i + 2;
                    if (token == userA || token == userB)
                        Check(item["createdBy"]!.GetValue<Guid>() == (token == userA ? users[0] : users[1]), "Another user's detail/export leaked");
                    Check(dt.Cell(rr, 4).GetString() == item["routeCode"]!.GetValue<string>() && dt.Cell(rr, 10).GetString() == (item["cause"]?.GetValue<string>() ?? "")
                        && dt.Cell(rr, 18).GetString() == item["createdByName"]!.GetValue<string>(), "Excel row/owner/cause differs from API");
                    Check(dt.Cell(rr, 12).DataType == XLDataType.Number && dt.Cell(rr, 14).DataType == XLDataType.Number && dt.Cell(rr, 15).DataType == XLDataType.Number, "Numeric Excel cells became text");
                    Check(dt.Cell(rr, 12).GetValue<decimal>() == item["quantity"]!.GetValue<decimal>() && dt.Cell(rr, 14).GetValue<decimal>() == item["unitPriceSnapshot"]!.GetValue<decimal>()
                        && dt.Cell(rr, 15).GetValue<decimal>() == item["amountSnapshot"]!.GetValue<decimal>(), "Export financial snapshot mismatch");
                    foreach (var (field, column) in new[] { ("assetSourceCode", 6), ("componentName", 8), ("componentSpecification", 9), ("documentNumber", 16), ("documentName", 17) })
                        if (item[field] == null) Check(dt.Cell(rr, column).IsEmpty(), "NULL not exported as blank: " + field);
                    Check(!dt.Cell(rr, 20).HasFormula, "Formula injection in note");
                    Check(dt.Cell(rr, 19).DataType == XLDataType.DateTime, "Date cell is not a date");
                }
            }
            foreach (var token in new[] { admin, userA, userB, emptyUser })
            {
                await VerifyExport(token, scope);
                foreach (var filter in new[] { $"RouteId={routes[1].Id}", $"PeriodId={period.Id}", $"AssetId={assets[0].Id}", $"RepairActionId={action.Id}",
                    $"ComponentTypeId={component.Id}", $"DocumentId={document.Id}", "Search=B-exclusive", "Search=not-matching", $"PeriodId={otherPeriod.Id}",
                    $"CreatedBy={users[1]}&UserId={adminId}&AccountId={adminId}&Role=ADMIN" })
                    await VerifyExport(token, scope + "&" + filter);
            }
            foreach (var (token, count, amount) in new[] { (userA, 3, 150m), (userB, 3, 450m) })
            {
                var s = await Report("summary", scope, token);
                Check(s["totalRoutes"]!.GetValue<int>() == 2 && s["totalRecords"]!.GetValue<int>() == count && s["totalAmount"]!.GetValue<decimal>() == amount, "Cross-owner multi-route leak");
            }
            await VerifyExport(userA, $"Year={year}&Quarter=4");
            var snapshot = (await Report("details", $"PeriodId={otherPeriod.Id}", userA))["items"]!.AsArray().Single(x => x!["repairRecordId"]!.GetValue<Guid>() == snapshotId)!;
            Check(snapshot["unitPriceSnapshot"]!.GetValue<decimal>() == 120000 && snapshot["amountSnapshot"]!.GetValue<decimal>() == 240000, "Price change rewrote snapshot");
            await Send("GET", reportRoot + "export", status: 401);
            await Send("GET", reportRoot + "export?Quarter=5", userA, status: 400);
            await Send("GET", reportRoot + "export?RouteId=ALL", admin, status: 400);
            await db.RepairRecords.Where(x => x.Id == legacy.Id).ExecuteUpdateAsync(x => x.SetProperty(r => r.Note, new string('x', 32768)));
            await Send("GET", reportRoot + "export?PeriodId=" + otherPeriod.Id, userA, status: 400);
            await db.RepairRecords.Where(x => x.Id == legacy.Id).ExecuteUpdateAsync(x => x.SetProperty(r => r.Note, (string?)null));
            var swagger = (await Send("GET", "/swagger/v1/swagger.json"))!;
            Check(swagger["paths"]![causeRoot]!["post"] != null && swagger["paths"]![causeRoot + "/{id}"]!["put"] != null, "DamageCause Swagger missing");
            Check(swagger["components"]!["schemas"]!["CreateRepairRecordRequest"]!["properties"]!["damageCauseId"] != null
                && swagger["components"]!["schemas"]!["RepairReportSummaryResponse"]!["properties"]!["totalRoutes"] != null, "Swagger new fields missing");
            Check(swagger["components"]!["schemas"]!["RepairRecordResponse"]!["properties"]!["damageCauseName"] != null
                && swagger["components"]!["schemas"]!["DamageCauseResponse"]!["properties"]!["causeName"] != null, "Swagger response fields missing");
            Check(swagger["paths"]![reportRoot + "export"]!["get"]!["responses"]!["200"]!["content"]!["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"]!["schema"]!["format"]!.GetValue<string>() == "binary", "Swagger export is not binary");
            VerifyExactDecimals(Check);
            Console.WriteLine($"PASS: {checks} customer checks: DamageCause, snapshots, multi-route ownership, XLSX, filters, Swagger, precision.");
        }
        finally
        {
            db.ChangeTracker.Clear();
            if (seeded)
            {
                var assetIds = assets.Select(x => x.Id).ToArray(); var routeIds = routes.Select(x => x.Id).ToArray();
                await db.RepairRecords.Where(x => assetIds.Contains(x.AssetId)).ExecuteDeleteAsync();
                await db.AssetComponents.Where(x => x.Id == membership.Id).ExecuteDeleteAsync();
                await db.PriceItems.Where(x => x.Id == price.Id).ExecuteDeleteAsync();
                await db.Documents.Where(x => x.Id == document.Id).ExecuteDeleteAsync();
                await db.ComponentTypes.Where(x => x.Id == component.Id).ExecuteDeleteAsync();
                await db.RepairActions.Where(x => x.Id == action.Id).ExecuteDeleteAsync();
                await db.MaintenancePeriods.Where(x => x.Id == period.Id || x.Id == otherPeriod.Id).ExecuteDeleteAsync();
                await db.Assets.Where(x => assetIds.Contains(x.Id)).ExecuteDeleteAsync();
                await db.Routes.Where(x => routeIds.Contains(x.Id)).ExecuteDeleteAsync();
            }
            await db.DamageCauses.Where(x => causes.Contains(x.Id)).ExecuteDeleteAsync();
            await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
            Console.WriteLine("Customer fixture cleanup completed.");
        }
    }

    private static void VerifyExactDecimals(Action<bool, string> check)
    {
        const decimal amount = 9007199254740993.01m;
        var data = new RepairReportExportData
        {
            Summary = new() { TotalAmount = amount },
            Details = new() { new() { Quantity = 123.456m, UnitPriceSnapshot = amount, AmountSnapshot = amount } }
        };
        var bytes = new RepairReportWorkbookWriter().Write(new(), data, null);
        using var zip = new ZipArchive(new MemoryStream(bytes));
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream = zip.GetEntry("xl/worksheets/sheet2.xml")!.Open();
        var xml = XDocument.Load(stream);
        foreach (var address in new[] { "N2", "O2" })
        {
            var cell = xml.Descendants(ns + "c").Single(x => (string?)x.Attribute("r") == address);
            check((string?)cell.Attribute("t") == "n" && cell.Element(ns + "v")!.Value == amount.ToString(CultureInfo.InvariantCulture), "Decimal converted through double: " + address);
        }
    }

    private static async Task VerifyMigrationAsync(AppDbContext db)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        if (pending.Length != 1 || !pending[0].EndsWith("_AddDamageCauses"))
            throw new Exception("Expected exactly one pending AddDamageCauses migration; refusing unrelated migrations.");
        async Task<List<string>> ReadHistory()
        {
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT \"Id\", cause, quantity, unit, unit_price_snapshot, amount_snapshot, created_by, created_at FROM \"RepairRecords\" ORDER BY \"Id\"";
            await using var reader = await command.ExecuteReaderAsync();
            var result = new List<string>();
            while (await reader.ReadAsync())
                result.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "<NULL>" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))));
            return result;
        }
        var before = await ReadHistory();
        await db.Database.MigrateAsync();
        var after = await ReadHistory();
        if (!before.SequenceEqual(after) || await db.RepairRecords.AnyAsync(x => x.DamageCauseId != null))
            throw new Exception("Migration modified legacy history");
        Console.WriteLine($"PASS: AddDamageCauses migration; {before.Count} existing RepairRecord histories unchanged; nullable FK remains null.");
    }
}

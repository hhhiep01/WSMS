using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Domain.Entity;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

internal static class RepairReportTests
{
    public static async Task RunAsync()
    {
        var connection = Environment.GetEnvironmentVariable("REPAIR_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Development REPAIR_TEST_CONNECTION is required");
        var email = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_EMAIL")!;
        var password = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_PASSWORD")!;
        using var http = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("REPAIR_TEST_URL") ?? "http://localhost:5141"),
            Timeout = TimeSpan.FromSeconds(30)
        };
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
        await using var db = new AppDbContext(options);
        var checks = 0;
        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            checks++;
        }
        async Task<JsonNode?> Send(string method, string path, string? token = null, object? body = null, int status = 200)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null) request.Content = JsonContent.Create(body);
            using var response = await http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            Check((int)response.StatusCode == status, $"{path}: expected {status}, got {(int)response.StatusCode}: {text}");
            return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
        }
        var admin = (await Send("POST", "/api/Auth/login", body: new { userEmail = email, password }))!["result"]!["token"]!.GetValue<string>();
        var adminId = await db.Users.Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
        var tag = "report-" + Guid.NewGuid().ToString("N");
        var usedYears = await db.MaintenancePeriods.Select(x => x.Year).Distinct().ToListAsync();
        var year = Enumerable.Range(7000, 2000).First(x => !usedYears.Contains(x) && !usedYears.Contains(x + 1));
        var routeA = new Route { Id = Guid.NewGuid(), RouteCode = tag + "A", RouteName = "Report route A" };
        var routeB = new Route { Id = Guid.NewGuid(), RouteCode = tag + "B", RouteName = "Report route B" };
        var assetA = new Asset { Id = Guid.NewGuid(), RouteId = routeA.Id, AssetName = tag + " asset", SourceCode = tag, ManagementSymbol = "MS", QcvnCode = "QCVN" };
        var assetB = new Asset { Id = Guid.NewGuid(), RouteId = routeB.Id, AssetName = "Other asset", IsActive = false };
        var q3 = new MaintenancePeriod { Id = Guid.NewGuid(), Year = year, Quarter = 3, Status = "LOCKED", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var q4 = new MaintenancePeriod { Id = Guid.NewGuid(), Year = year, Quarter = 4, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var nextYear = new MaintenancePeriod { Id = Guid.NewGuid(), Year = year + 1, Quarter = 3, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var action = new RepairAction { Id = Guid.NewGuid(), ActionCode = tag, ActionName = "Reflective film", IsActive = false };
        var otherAction = new RepairAction { Id = Guid.NewGuid(), ActionCode = tag + "B", ActionName = "Other repair" };
        var component = new ComponentType { Id = Guid.NewGuid(), ComponentName = tag, Specification = "1m x 2m", IsActive = false };
        var document = new Document { Id = Guid.NewGuid(), DocumentNumber = tag, DocumentName = "Report document", DocumentDate = new DateOnly(2026, 9, 1), CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
        var price = new PriceItem { Id = Guid.NewGuid(), RepairActionId = action.Id, Year = year, Unit = "m²", UnitPrice = 120000 };
        var userId = Guid.Empty;
        var extraUserIds = new List<Guid>();
        var seeded = false;
        var records = new List<RepairRecord>();
        try
        {
            var userEmail = tag + "@example.test";
            var pass = Guid.NewGuid().ToString("N") + "!Aa1";
            userId = Guid.Parse((await Send("POST", "/api/Auth/register", body: new { email = userEmail, password = pass, confirmPassword = pass, fullName = tag }))!["result"]!["id"]!.GetValue<string>());
            var user = (await Send("POST", "/api/Auth/login", body: new { userEmail, password = pass }))!["result"]!["token"]!.GetValue<string>();
            async Task<string> RegisterUser(string suffix)
            {
                var accountEmail = tag + suffix + "@example.test";
                extraUserIds.Add(Guid.Parse((await Send("POST", "/api/Auth/register", body: new { email = accountEmail, password = pass, confirmPassword = pass, fullName = tag + suffix }))!["result"]!["id"]!.GetValue<string>()));
                return (await Send("POST", "/api/Auth/login", body: new { userEmail = accountEmail, password = pass }))!["result"]!["token"]!.GetValue<string>();
            }
            var userB = await RegisterUser("B");
            var emptyUser = await RegisterUser("Empty");
            RepairRecord Row(Asset asset, MaintenancePeriod period, decimal quantity, string unit, decimal unitPrice, Guid creator) => new()
            {
                Id = Guid.NewGuid(), PeriodId = period.Id, AssetId = asset.Id,
                RepairActionId = action.Id, PriceItemId = price.Id,
                Quantity = quantity, Unit = unit, UnitPriceSnapshot = unitPrice,
                AmountSnapshot = quantity * unitPrice, Cause = "Report cause",
                CreatedBy = creator, CreatedDate = DateTime.UtcNow
            };
            records.Add(Row(assetA, q3, 2.5m, "m²", 120000, adminId));
            records.Add(Row(assetA, q3, 1.5m, "m²", 120000, userId));
            records.Add(Row(assetA, q3, 3, "cái", 10, userId));
            records.Add(Row(assetB, q3, 2, "cái", 10, adminId));
            records.Add(Row(assetB, q4, 100, "m²", 50, adminId));
            records.Add(Row(assetA, nextYear, 1, "m²", 70, adminId));
            records.Add(Row(assetA, q3, 999, "m²", 1, adminId));
            records[0].ComponentTypeId = component.Id;
            records[0].DocumentId = document.Id;
            records[0].Note = "Report note";
            records[0].CreatedBy = extraUserIds[0];
            records[0].Cause = "Report cause B-exclusive";
            records[2].RepairActionId = otherAction.Id;
            records[2].PriceItemId = null;
            records[3].RepairActionId = otherAction.Id;
            records[3].PriceItemId = null;
            records[6].IsDeleted = true;
            db.AddRange(routeA, routeB, assetA, assetB, q3, q4, nextYear, action, otherAction, component, document, price);
            db.AddRange(records);
            await db.SaveChangesAsync();
            seeded = true;
            db.ChangeTracker.Clear();
            // A real master-price update must not change report snapshots or units.
            await Send("PUT", $"/api/price-items/{price.Id}", admin,
                new { repairActionId = action.Id, year, unit = "changed unit", unitPrice = 130000 });
            var before = await db.RepairRecords.AsNoTracking().Where(x => x.AssetId == assetA.Id || x.AssetId == assetB.Id)
                .OrderBy(x => x.Id).Select(x => new { x.Id, x.Quantity, x.Unit, x.UnitPriceSnapshot, x.AmountSnapshot, x.CreatedBy, x.ModifiedBy, x.ModifiedDate }).ToListAsync();
            const string root = "/api/repair-records/report/";
            foreach (var endpoint in new[] { "summary", "details", "by-route" })
            {
                await Send("GET", root + endpoint, status: 401);
                await Send("GET", root + endpoint, user);
                await Send("POST", root + endpoint, admin, status: 405);
            }
            var swagger = await Send("GET", "/swagger/v1/swagger.json");
            foreach (var endpoint in new[] { "summary", "details", "by-route" })
                Check(swagger!["paths"]![root + endpoint]!["get"]!["responses"]!["200"]!["content"]!["application/json"]!["schema"]!["allOf"] != null, "Swagger wrapped result schema missing");
            Check(swagger!["components"]!["schemas"]!["RepairReportDetailItem"]!["properties"]!["documentDate"]!["format"]!.GetValue<string>() == "date", "Document date Swagger mismatch");
            async Task<JsonNode> Report(string endpoint, string filter) =>
                (await Send("GET", root + endpoint + "?" + filter, admin))!["result"]!;
            var scope = $"Year={year}&Quarter=3";
            // Real tokens, shared asset/route/period, distinct owners. Every endpoint must
            // apply ownership before search, grouping, counts and pagination.
            async Task VerifyOwner(string token, Guid owner, string filter, params RepairRecord[] expected)
            {
                async Task<JsonNode> Own(string endpoint) =>
                    (await Send("GET", root + endpoint + "?" + filter, token))!["result"]!;
                var s = await Own("summary");
                var d = await Own("details");
                var r = (await Own("by-route")).AsArray();
                var rows = d["items"]!.AsArray();
                Check(s["totalRecords"]!.GetValue<int>() == expected.Length && d["totalCount"]!.GetValue<int>() == expected.Length, "Scoped counts leaked");
                Check(s["totalAssets"]!.GetValue<int>() == expected.Select(x => x.AssetId).Distinct().Count(), "Scoped distinct assets leaked");
                Check(s["totalAmount"]!.GetValue<decimal>() == expected.Sum(x => x.AmountSnapshot), "Scoped amount leaked");
                Check(rows.All(x => x!["createdBy"]!.GetValue<Guid>() == owner)
                    && rows.Select(x => x!["repairRecordId"]!.GetValue<Guid>()).OrderBy(x => x).SequenceEqual(expected.Select(x => x.Id).OrderBy(x => x)), "Other owner's details exposed");
                var quantities = s["quantityByUnit"]!.AsArray().ToDictionary(x => x!["unit"]!.GetValue<string>(), x => x!["quantity"]!.GetValue<decimal>());
                var expectedUnits = expected.GroupBy(x => x.Unit).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
                Check(quantities.Count == expectedUnits.Count && expectedUnits.All(x => quantities.TryGetValue(x.Key, out var value) && value == x.Value), "Scoped units leaked");
                Check(r.Sum(x => x!["totalRecords"]!.GetValue<int>()) == expected.Length
                    && r.Sum(x => x!["totalAmount"]!.GetValue<decimal>()) == expected.Sum(x => x.AmountSnapshot), "Scoped route totals leaked");
                Check(r.Sum(x => x!["totalAssets"]!.GetValue<int>()) == expected.Select(x => x.AssetId).Distinct().Count()
                    && r.Count == (expected.Length == 0 ? 0 : 1), "Scoped route assets/groups leaked");
            }
            foreach (var (token, owner) in new[] { (user, userId), (userB, extraUserIds[0]), (emptyUser, extraUserIds[1]) })
            {
                var owned = records.Take(4).Where(x => x.CreatedBy == owner).ToArray();
                await VerifyOwner(token, owner, scope, owned);
                await VerifyOwner(token, owner, scope + $"&RouteId={routeA.Id}&PeriodId={q3.Id}&AssetId={assetA.Id}", owned);
                await VerifyOwner(token, owner, scope + "&Search=B-exclusive", owned.Where(x => x.Id == records[0].Id).ToArray());
                await VerifyOwner(token, owner, scope + $"&RepairActionId={otherAction.Id}", owned.Where(x => x.RepairActionId == otherAction.Id).ToArray());
                await VerifyOwner(token, owner, scope + $"&ComponentTypeId={component.Id}&DocumentId={document.Id}", owned.Where(x => x.Id == records[0].Id).ToArray());
                await VerifyOwner(token, owner, scope + $"&CreatedBy={adminId}&CreatedById={extraUserIds[0]}&UserId={extraUserIds[0]}&CreatorId={adminId}&Role=ADMIN", owned);
                await VerifyOwner(token, owner, $"Year={year}&Quarter=4");
                await VerifyOwner(token, owner, $"Year={year + 1}");
                await VerifyOwner(token, owner, scope + $"&RouteId={routeB.Id}");
                var pagedIds = new List<Guid>();
                for (var page = 1; page <= Math.Max(1, owned.Length + 1); page++)
                {
                    var p = (await Send("GET", root + $"details?{scope}&PageSize=1&PageNumber={page}", token))!["result"]!;
                    Check(p["totalCount"]!.GetValue<int>() == owned.Length && p["totalPages"]!.GetValue<int>() == owned.Length, "Paging metadata includes another owner");
                    pagedIds.AddRange(p["items"]!.AsArray().Select(x => x!["repairRecordId"]!.GetValue<Guid>()));
                }
                Check(pagedIds.OrderBy(x => x).SequenceEqual(owned.Select(x => x.Id).OrderBy(x => x)), "Scoped paging leaked or repeated rows");
            }
            foreach (var endpoint in new[] { "summary", "details", "by-route" })
                Check(swagger!["paths"]![root + endpoint]!["get"]!["description"]!.GetValue<string>().Contains("USER: authenticated account's own"), "Swagger ownership description missing");
            var summary = await Report("summary", scope);
            Check(summary["totalRecords"]!.GetValue<int>() == 4 && summary["totalAssets"]!.GetValue<int>() == 2, "Count/distinct assets failed");
            Check(summary["totalAmount"]!.GetValue<decimal>() == 480050, "Amount snapshots not summed");
            Check(summary["totalQuantity"] == null, "Meaningless cross-unit quantity exposed");
            var quantities = summary["quantityByUnit"]!.AsArray().ToDictionary(x => x!["unit"]!.GetValue<string>(), x => x!["quantity"]!.GetValue<decimal>());
            Check(quantities.Count == 2 && quantities["m²"] == 4 && quantities["cái"] == 5, "Quantity by snapshot unit failed");
            var detail = await Report("details", scope + "&PageSize=100");
            var items = detail["items"]!.AsArray();
            Check(items.Count == 4 && detail["totalCount"]!.GetValue<int>() == 4, "Details count mismatch");
            Check(items.Sum(x => x!["amountSnapshot"]!.GetValue<decimal>()) == summary["totalAmount"]!.GetValue<decimal>(), "Summary/details disagree");
            var first = items.Single(x => x!["repairRecordId"]!.GetValue<string>() == records[0].Id.ToString())!;
            Check(first["unitPriceSnapshot"]!.GetValue<decimal>() == 120000 && first["amountSnapshot"]!.GetValue<decimal>() == 300000 && first["unit"]!.GetValue<string>() == "m²", "Current price leaked into detail");
            Check(first["documentDate"]!.GetValue<string>() == "2026-09-01" && first["managementSymbol"]!.GetValue<string>() == "MS"
                && first["qcvnCode"]!.GetValue<string>() == "QCVN" && first["componentSpecification"]!.GetValue<string>() == "1m x 2m", "Export display projection missing");
            Check(first["priceItem"] == null && first["createdByAccount"] == null && first["asset"] == null, "Navigation objects leaked");
            var nullRow = items.Single(x => x!["repairRecordId"]!.GetValue<string>() == records[3].Id.ToString())!;
            Check(nullRow["assetSourceCode"] == null && nullRow["documentDate"] == null && nullRow["componentTypeId"] == null, "Null handling failed");
            var routes = (await Report("by-route", scope)).AsArray();
            Check(routes.Count == 2 && routes.Sum(x => x!["totalAmount"]!.GetValue<decimal>()) == 480050, "Route totals disagree");
            Check(routes.Single(x => x!["routeId"]!.GetValue<string>() == routeA.Id.ToString())!["totalAssets"]!.GetValue<int>() == 1, "Per-route distinct count failed");
            foreach (var (filter, count) in new[]
            {
                ($"RouteId={routeA.Id}", 3), ($"RouteId={routeB.Id}", 1),
                ($"PeriodId={q3.Id}", 4), ($"AssetId={assetB.Id}", 1),
                ($"RepairActionId={otherAction.Id}", 2), ($"ComponentTypeId={component.Id}", 1),
                ($"DocumentId={document.Id}", 1), ("Search=Other%20asset", 1),
                ("Search=Reflective%20film", 2), ($"Search={tag}", 3), ("Search=Report%20cause", 4),
                ($"PeriodId={q4.Id}", 0), ($"RouteId={Guid.NewGuid()}", 0)
            })
            {
                var s = await Report("summary", scope + "&" + filter);
                var d = await Report("details", scope + "&" + filter);
                var r = (await Report("by-route", scope + "&" + filter)).AsArray();
                Check(s["totalRecords"]!.GetValue<int>() == count && d["totalCount"]!.GetValue<int>() == count, "Filter disagreement: " + filter);
                Check(s["totalAmount"]!.GetValue<decimal>() == r.Sum(x => x!["totalAmount"]!.GetValue<decimal>()), "Filtered route total disagreement");
            }
            Check((await Report("summary", $"Year={year}&Quarter=4"))["totalRecords"]!.GetValue<int>() == 1, "Quarter filter failed");
            Check((await Report("summary", $"Year={year + 1}"))["totalAmount"]!.GetValue<decimal>() == 70, "Year filter failed");
            var empty = await Report("summary", scope + $"&PeriodId={q4.Id}");
            Check(empty["totalRecords"]!.GetValue<int>() == 0 && empty["totalAssets"]!.GetValue<int>() == 0
                && empty["totalAmount"]!.GetValue<decimal>() == 0 && empty["quantityByUnit"]!.AsArray().Count == 0, "Empty summary not zero");
            var page1 = await Report("details", scope + "&PageNumber=1&PageSize=2");
            var page2 = await Report("details", scope + "&PageNumber=2&PageSize=2");
            var ids = page1["items"]!.AsArray().Concat(page2["items"]!.AsArray()).Select(x => x!["repairRecordId"]!.GetValue<string>()).ToArray();
            Check(ids.Distinct().Count() == 4 && ids.SequenceEqual(items.Select(x => x!["repairRecordId"]!.GetValue<string>())), "Stable paging failed");
            Check((await Report("details", scope + "&PageNumber=2147483647&PageSize=100"))["items"]!.AsArray().Count == 0, "Large page overflow");
            Check((await Report("summary", scope + "&PageNumber=2&PageSize=1"))["totalRecords"]!.GetValue<int>() == 4, "Summary incorrectly paginated");
            Check((await Report("by-route", scope + "&PageSize=1")).AsArray().Count == 2, "Route groups incorrectly paginated");
            foreach (var query in new[] { "Year=0", "Year=10000", "Quarter=0", "Quarter=5", "RouteId=invalid", "AssetId=00000000-0000-0000-0000-000000000000", "PageNumber=0", "PageSize=101", "Search=" + new string('x', 201) })
                await Send("GET", root + "summary?" + query, admin, status: 400);
            var after = await db.RepairRecords.AsNoTracking().Where(x => x.AssetId == assetA.Id || x.AssetId == assetB.Id)
                .OrderBy(x => x.Id).Select(x => new { x.Id, x.Quantity, x.Unit, x.UnitPriceSnapshot, x.AmountSnapshot, x.CreatedBy, x.ModifiedBy, x.ModifiedDate }).ToListAsync();
            Check(before.SequenceEqual(after), "Reports mutated stored records");
            Console.WriteLine($"PASS: {checks} report checks: totals, units, snapshots, filters, paging, nulls, authorization, Swagger, read-only.");
        }
        finally
        {
            db.ChangeTracker.Clear();
            if (seeded)
            {
                await db.RepairRecords.Where(x => x.AssetId == assetA.Id || x.AssetId == assetB.Id).ExecuteDeleteAsync();
                await db.PriceItems.Where(x => x.Id == price.Id).ExecuteDeleteAsync();
                await db.Documents.Where(x => x.Id == document.Id).ExecuteDeleteAsync();
                await db.ComponentTypes.Where(x => x.Id == component.Id).ExecuteDeleteAsync();
                await db.RepairActions.Where(x => x.Id == action.Id || x.Id == otherAction.Id).ExecuteDeleteAsync();
                await db.MaintenancePeriods.Where(x => x.Id == q3.Id || x.Id == q4.Id || x.Id == nextYear.Id).ExecuteDeleteAsync();
                await db.Assets.Where(x => x.Id == assetA.Id || x.Id == assetB.Id).ExecuteDeleteAsync();
                await db.Routes.Where(x => x.Id == routeA.Id || x.Id == routeB.Id).ExecuteDeleteAsync();
            }
            if (userId != Guid.Empty) await db.Users.Where(x => x.Id == userId).ExecuteDeleteAsync();
            if (extraUserIds.Count > 0) await db.Users.Where(x => extraUserIds.Contains(x.Id)).ExecuteDeleteAsync();
            Console.WriteLine("Report fixture cleanup completed.");
        }
    }
}

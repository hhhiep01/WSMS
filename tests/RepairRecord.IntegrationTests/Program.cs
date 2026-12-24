using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Domain.Entity;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

if (Environment.GetEnvironmentVariable("REPAIR_TEST_CORS") == "1")
{
    await CorsTests.RunAsync();
    return;
}

if (Environment.GetEnvironmentVariable("REPAIR_TEST_LOOKUPS") == "1")
{
    await LookupAuthorizationTests.RunAsync();
    return;
}

if (Environment.GetEnvironmentVariable("REPAIR_TEST_REPORTS") == "1")
{
    await RepairReportTests.RunAsync();
    return;
}

if (Environment.GetEnvironmentVariable("REPAIR_TEST_CUSTOMER") == "1")
{
    await CustomerReportingTests.RunAsync();
    return;
}

// Development only. Fixtures are uniquely identified and cleaned in FK order.
var connection = Environment.GetEnvironmentVariable("REPAIR_TEST_CONNECTION")
    ?? throw new InvalidOperationException("REPAIR_TEST_CONNECTION is required");
var email = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_EMAIL")
    ?? throw new InvalidOperationException("REPAIR_TEST_ADMIN_EMAIL is required");
var password = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_PASSWORD")
    ?? throw new InvalidOperationException("REPAIR_TEST_ADMIN_PASSWORD is required");
using var client = new HttpClient
{
    BaseAddress = new Uri(Environment.GetEnvironmentVariable("REPAIR_TEST_URL") ?? "http://localhost:5141"),
    Timeout = TimeSpan.FromSeconds(30)
};
var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
await using var db = new AppDbContext(options);
var checks = 0;
void Check(bool value, string message)
{
    if (!value) throw new Exception(message);
    checks++;
}
async Task<JsonNode?> Send(string method, string path, string? token = null, object? body = null, int expected = 200)
{
    using var request = new HttpRequestMessage(new HttpMethod(method), path);
    if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    if (body != null) request.Content = JsonContent.Create(body);
    using var response = await client.SendAsync(request);
    var text = await response.Content.ReadAsStringAsync();
    Check((int)response.StatusCode == expected, $"{method} {path}: expected {expected}, got {(int)response.StatusCode}: {text}");
    return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
}
async Task<string> Login(string userEmail, string pass) =>
    (await Send("POST", "/api/Auth/login", body: new { userEmail, password = pass }))!["result"]!["token"]!.GetValue<string>();
Guid Id(JsonNode? response) => Guid.Parse(response!["result"]!["id"]!.GetValue<string>());
var admin = await Login(email, password);
var adminId = await db.Users.Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
var tag = "rr-test-" + Guid.NewGuid().ToString("N");
var users = new List<Guid>();
var route = new Route { Id = Guid.NewGuid(), RouteCode = tag, RouteName = tag };
var type = new AssetType { Id = Guid.NewGuid(), TypeCode = tag, TypeName = tag };
var otherType = new AssetType { Id = Guid.NewGuid(), TypeCode = tag + "-other", TypeName = tag + "-other" };
var asset = new Asset { Id = Guid.NewGuid(), RouteId = route.Id, AssetTypeId = type.Id, SourceCode = tag, AssetName = "Test signal" };
var component = new ComponentType { Id = Guid.NewGuid(), ComponentName = tag, Specification = "1m x 2m" };
var unrelated = new ComponentType { Id = Guid.NewGuid(), ComponentName = tag + "-other" };
var membership = new AssetComponent { Id = Guid.NewGuid(), AssetId = asset.Id, ComponentTypeId = component.Id, Quantity = 1 };
var action = new RepairAction { Id = Guid.NewGuid(), AssetTypeId = type.Id, ActionCode = tag, ActionName = "Replace reflective film" };
var generic = new RepairAction { Id = Guid.NewGuid(), ActionCode = tag + "-generic", ActionName = "Generic action" };
var incompatible = new RepairAction { Id = Guid.NewGuid(), AssetTypeId = otherType.Id, ActionCode = tag + "-other", ActionName = "Other type action" };
var period = new MaintenancePeriod { Id = Guid.NewGuid(), Quarter = 1, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
var target = new MaintenancePeriod { Id = Guid.NewGuid(), Quarter = 2, Status = "OPEN", CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
var document = new Document { Id = Guid.NewGuid(), DocumentName = tag, CreatedBy = adminId, CreatedDate = DateTime.UtcNow };
var price = new PriceItem { Id = Guid.NewGuid(), RepairActionId = action.Id, Unit = "m²", UnitPrice = 120000 };
var zeroPrice = new PriceItem { Id = Guid.NewGuid(), RepairActionId = generic.Id, Unit = "item", UnitPrice = 0 };
var seeded = false;
try
{
    var usedYears = await db.MaintenancePeriods.Select(x => x.Year).Distinct().ToListAsync();
    var year = Enumerable.Range(7000, 2000).First(x => !usedYears.Contains(x) && !usedYears.Contains(x + 1));
    period.Year = target.Year = price.Year = zeroPrice.Year = year;
    db.AddRange(route, type, otherType, asset, component, unrelated, membership, action, generic, incompatible, period, target, document, price, zeroPrice);
    await db.SaveChangesAsync();
    seeded = true;
    db.ChangeTracker.Clear();
    async Task<string> Register(string suffix)
    {
        var pass = Guid.NewGuid().ToString("N") + "!Aa1";
        var mail = $"{tag}-{suffix}@example.test";
        users.Add(Id(await Send("POST", "/api/Auth/register", body: new { email = mail, password = pass, confirmPassword = pass, fullName = tag + suffix })));
        return await Login(mail, pass);
    }
    var userA = await Register("a");
    var userB = await Register("b");
    Dictionary<string, object?> Body(decimal quantity = 2.08m) => new()
    {
        ["periodId"] = period.Id, ["assetId"] = asset.Id, ["repairActionId"] = action.Id,
        ["componentTypeId"] = component.Id, ["documentId"] = document.Id,
        ["quantity"] = quantity, ["cause"] = "  Peeling film  ", ["note"] = "  note  "
    };
    var swagger = await Send("GET", "/swagger/v1/swagger.json");
    Check(swagger!["paths"]!["/api/repair-records"]!["post"] != null, "Swagger RepairRecord missing");
    var fields = swagger["components"]!["schemas"]!["CreateRepairRecordRequest"]!["properties"]!;
    Check(fields["unitPriceSnapshot"] == null && fields["createdBy"] == null && fields["priceItemId"] == null, "Trusted fields exposed in request");
    await Send("GET", "/api/repair-records", expected: 401);
    var spoof = Body();
    spoof["createdBy"] = users[1]; spoof["unit"] = "fake"; spoof["unitPriceSnapshot"] = 1;
    spoof["amountSnapshot"] = 1; spoof["priceItemId"] = zeroPrice.Id;
    var recordId = Id(await Send("POST", "/api/repair-records", userA, spoof));
    var record = (await Send("GET", $"/api/repair-records/{recordId}", userA))!["result"]!;
    Check(record["unit"]!.GetValue<string>() == "m²" && record["unitPriceSnapshot"]!.GetValue<decimal>() == 120000
        && record["amountSnapshot"]!.GetValue<decimal>() == 249600, "Server calculation/spoof protection failed");
    Check(Guid.Parse(record["createdBy"]!.GetValue<string>()) == users[0] && record["priceItemId"]!.GetValue<string>() == price.Id.ToString(), "Creator/price spoof accepted");
    Check(record["cause"]!.GetValue<string>() == "Peeling film" && record["note"]!.GetValue<string>() == "note", "Trim failed");
    Check(record["routeCode"]!.GetValue<string>() == tag && record["componentSpecification"]!.GetValue<string>() == "1m x 2m", "Related display mapping failed");
    Check(record["createdByAccount"] == null && record["asset"] == null, "Navigation exposed");
    await Send("GET", $"/api/repair-records/{recordId}", admin);
    foreach (var method in new[] { "GET", "PUT", "DELETE" })
        await Send(method, $"/api/repair-records/{recordId}", userB, method == "PUT" ? Body() : null, 404);
    var listB = (await Send("GET", $"/api/repair-records?PeriodId={period.Id}&CreatedBy={users[0]}", userB))!["result"]!;
    Check(listB["totalCount"]!.GetValue<int>() == 0, "Creator query bypassed ownership");
    var listA = (await Send("GET", $"/api/repair-records?PeriodId={period.Id}&CreatedBy={users[1]}", userA))!["result"]!;
    Check(listA["totalCount"]!.GetValue<int>() == 1, "USER creator filter should not override authenticated owner");

    await Send("PUT", $"/api/price-items/{price.Id}", admin, new { repairActionId = action.Id, year, unit = "new unit", unitPrice = 130000 });
    var historical = (await Send("GET", $"/api/repair-records/{recordId}", userA))!["result"]!;
    Check(historical["unitPriceSnapshot"]!.GetValue<decimal>() == 120000 && historical["amountSnapshot"]!.GetValue<decimal>() == 249600
        && historical["unit"]!.GetValue<string>() == "m²", "Master price edit changed historical snapshots");
    await Send("PUT", $"/api/repair-records/{recordId}", userA, Body(2));
    var edited = (await Send("GET", $"/api/repair-records/{recordId}", userA))!["result"]!;
    Check(edited["amountSnapshot"]!.GetValue<decimal>() == 260000 && edited["unit"]!.GetValue<string>() == "new unit"
        && edited["modifiedBy"]!.GetValue<string>() == users[0].ToString()
        && edited["createdDate"]!.GetValue<string>() == record["createdDate"]!.GetValue<string>(), "Edit repricing/audit failed");

    foreach (var quantity in new[] { 0m, -1m, 0.0001m, 1000000000000000m, 999999999999999.999m })
        await Send("POST", "/api/repair-records", userA, Body(quantity), 400);
    foreach (var field in new[] { "periodId", "assetId", "repairActionId", "componentTypeId", "documentId" })
    {
        var invalid = Body(); invalid[field] = Guid.NewGuid();
        await Send("POST", "/api/repair-records", userA, invalid, 400);
        invalid[field] = Guid.Empty;
        await Send("POST", "/api/repair-records", userA, invalid, 400);
    }
    var wrongComponent = Body(); wrongComponent["componentTypeId"] = unrelated.Id;
    await Send("POST", "/api/repair-records", userA, wrongComponent, 400);
    await Send("PUT", $"/api/repair-records/{recordId}", userA, wrongComponent, 400);
    var wrongAction = Body(); wrongAction["repairActionId"] = incompatible.Id;
    await Send("POST", "/api/repair-records", userA, wrongAction, 400);
    await db.Assets.Where(x => x.Id == asset.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
    await Send("POST", "/api/repair-records", userA, Body(), 400);
    await db.Assets.Where(x => x.Id == asset.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
    await db.RepairActions.Where(x => x.Id == action.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
    await Send("POST", "/api/repair-records", userA, Body(), 400);
    await db.RepairActions.Where(x => x.Id == action.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
    await db.ComponentTypes.Where(x => x.Id == component.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
    await Send("POST", "/api/repair-records", userA, Body(), 400);
    await db.ComponentTypes.Where(x => x.Id == component.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
    var optional = Body(); optional["componentTypeId"] = null; optional["documentId"] = null;
    optional["cause"] = null; optional["note"] = null; optional["repairActionId"] = generic.Id;
    await Send("POST", "/api/repair-records", userA, optional, 400);
    optional["cause"] = "Custom cause";
    var zeroId = Id(await Send("POST", "/api/repair-records", userB, optional));
    var zero = (await Send("GET", $"/api/repair-records/{zeroId}", userB))!["result"]!;
    Check(zero["amountSnapshot"]!.GetValue<decimal>() == 0 && zero["componentTypeId"] == null && zero["cause"]!.GetValue<string>() == "Custom cause", "Generic/zero-price/optional handling failed");

    // Missing price in a real target period year must fail, not become zero.
    await db.MaintenancePeriods.Where(x => x.Id == target.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Year, year + 1));
    var missingPrice = Body(); missingPrice["periodId"] = target.Id;
    await Send("POST", "/api/repair-records", userA, missingPrice, 400);
    await Send("PUT", $"/api/repair-records/{recordId}", userA, missingPrice, 400);
    await db.MaintenancePeriods.Where(x => x.Id == target.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Year, year));
    var duplicateId = Id(await Send("POST", "/api/repair-records", admin, Body()));
    var filtered = (await Send("GET", $"/api/repair-records?PeriodId={period.Id}&Year={year}&Quarter=1&RouteId={route.Id}&AssetId={asset.Id}&RepairActionId={action.Id}&ComponentTypeId={component.Id}&DocumentId={document.Id}&Search={tag}&PageSize=1", admin))!["result"]!;
    Check(filtered["totalCount"]!.GetValue<int>() == 2 && filtered["items"]!.AsArray().Count == 1, "Filters/pagination/duplicates failed");
    var creatorList = (await Send("GET", $"/api/repair-records?PeriodId={period.Id}&CreatedBy={users[0]}", admin))!["result"]!;
    Check(creatorList["totalCount"]!.GetValue<int>() == 1, "ADMIN creator filter failed");
    foreach (var query in new[] { "PageSize=0", "PageSize=101", "PageNumber=0", "Year=0", "Quarter=5", "AssetId=00000000-0000-0000-0000-000000000000" })
        await Send("GET", "/api/repair-records?" + query, userA, expected: 400);
    await Send("GET", $"/api/repair-records/{Guid.NewGuid()}", admin, expected: 404);

    foreach (var token in new[] { userA, admin })
    {
        await Send("PATCH", $"/api/maintenance-periods/{period.Id}/status", admin, new { status = "LOCKED" });
        await Send("POST", "/api/repair-records", token, Body(), 400);
        await Send("PUT", $"/api/repair-records/{recordId}", token, Body(), 400);
        await Send("DELETE", $"/api/repair-records/{recordId}", token, expected: 400);
        var move = Body(); move["periodId"] = target.Id;
        await Send("PUT", $"/api/repair-records/{recordId}", token, move, 400);
        await Send("GET", $"/api/repair-records/{recordId}", token);
    }
    await Send("PATCH", $"/api/maintenance-periods/{period.Id}/status", admin, new { status = "OPEN" });
    await Send("PATCH", $"/api/maintenance-periods/{target.Id}/status", admin, new { status = "LOCKED" });
    var targetMove = Body(); targetMove["periodId"] = target.Id;
    await Send("PUT", $"/api/repair-records/{recordId}", admin, targetMove, 400);
    await Send("PATCH", $"/api/maintenance-periods/{target.Id}/status", admin, new { status = "OPEN" });
    await Send("PUT", $"/api/repair-records/{recordId}", admin, targetMove);
    await Send("PUT", $"/api/repair-records/{recordId}", admin, Body());

    // DB delete restrictions must protect history.
    await Send("DELETE", $"/api/documents/{document.Id}", admin, expected: 400);
    await Send("DELETE", $"/api/price-items/{price.Id}", admin, expected: 400);
    Check(await db.Documents.AnyAsync(x => x.Id == document.Id) && await db.PriceItems.AnyAsync(x => x.Id == price.Id), "Restricted masters removed");

    // A competing period update holds a lock. Creation must wait and see LOCKED.
    await using (var lockDb = new AppDbContext(options))
    await using (var transaction = await lockDb.Database.BeginTransactionAsync())
    {
        await lockDb.MaintenancePeriods.Where(x => x.Id == period.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "LOCKED"));
        var blockedCreate = Send("POST", "/api/repair-records", userA, Body(), 400);
        await Task.Delay(500);
        Check(!blockedCreate.IsCompleted, "Mutation did not wait for concurrent period update");
        await transaction.CommitAsync();
        await blockedCreate;
    }
    await Send("PATCH", $"/api/maintenance-periods/{period.Id}/status", admin, new { status = "OPEN" });
    await Send("PUT", $"/api/price-items/{price.Id}", admin, new { repairActionId = action.Id, year, unit = "item", unitPrice = 0.01m });
    var roundId = Id(await Send("POST", "/api/repair-records", userA, Body(0.5m)));
    var rounded = (await Send("GET", $"/api/repair-records/{roundId}", userA))!["result"]!;
    Check(rounded["amountSnapshot"]!.GetValue<decimal>() == 0.01m, "Midpoint rounding is inconsistent");
    await Send("DELETE", $"/api/repair-records/{roundId}", userA);
    await Send("DELETE", $"/api/repair-records/{recordId}", userA);
    await Send("DELETE", $"/api/repair-records/{duplicateId}", admin);
    await Send("DELETE", $"/api/repair-records/{zeroId}", userB);
    await Send("GET", $"/api/repair-records/{recordId}", admin, expected: 404);
    Check(!await db.RepairRecords.AnyAsync(x => x.AssetId == asset.Id), "Rejected requests left records behind");
    Console.WriteLine($"PASS: {checks} checks: CRUD, snapshots, pricing, validation, ownership, locks, relations, filters, Swagger.");
}
finally
{
    db.ChangeTracker.Clear();
    if (seeded)
    {
        // Exact fixture IDs only; never reset or clean unrelated master data.
        await db.RepairRecords.Where(x => x.AssetId == asset.Id).ExecuteDeleteAsync();
        await db.AssetComponents.Where(x => x.Id == membership.Id).ExecuteDeleteAsync();
        await db.PriceItems.Where(x => x.Id == price.Id || x.Id == zeroPrice.Id).ExecuteDeleteAsync();
        await db.Documents.Where(x => x.Id == document.Id).ExecuteDeleteAsync();
        await db.MaintenancePeriods.Where(x => x.Id == period.Id || x.Id == target.Id).ExecuteDeleteAsync();
        await db.RepairActions.Where(x => x.Id == action.Id || x.Id == generic.Id || x.Id == incompatible.Id).ExecuteDeleteAsync();
        await db.Assets.Where(x => x.Id == asset.Id).ExecuteDeleteAsync();
        await db.ComponentTypes.Where(x => x.Id == component.Id || x.Id == unrelated.Id).ExecuteDeleteAsync();
        await db.AssetTypes.Where(x => x.Id == type.Id || x.Id == otherType.Id).ExecuteDeleteAsync();
        await db.Routes.Where(x => x.Id == route.Id).ExecuteDeleteAsync();
    }
    await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
    Console.WriteLine("Fixture cleanup completed.");
}

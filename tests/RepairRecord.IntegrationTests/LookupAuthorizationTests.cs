using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

internal static class LookupAuthorizationTests
{
    public static async Task RunAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("REPAIR_TEST_URL") ?? "http://localhost:5141") };
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("REPAIR_TEST_CONNECTION")!).Options);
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
        async Task<string> Login(string email, string password) =>
            (await Send("POST", "/api/Auth/login", body: new { userEmail = email, password }))!["result"]!["token"]!.GetValue<string>();
        var admin = await Login(Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_EMAIL")!, Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_PASSWORD")!);
        var tag = "lookup-" + Guid.NewGuid().ToString("N");
        var usedYears = await db.MaintenancePeriods.Select(x => x.Year).Distinct().ToListAsync();
        var year = Enumerable.Range(7000, 2000).First(x => !usedYears.Contains(x));
        var ids = new Dictionary<string, Guid>();
        var users = new List<Guid>();
        var masters = new List<(string Key, string Path, Guid Id, JsonObject Body, string Filter)>();
        try
        {
            var email = tag + "@example.test";
            var password = Guid.NewGuid().ToString("N") + "!Aa1";
            users.Add((await Send("POST", "/api/Auth/register", body: new { email, password, confirmPassword = password, fullName = tag }))!["result"]!["id"]!.GetValue<Guid>());
            var user = await Login(email, password);
            // All master fixtures are CREATED through ADMIN HTTP, not direct database seeding.
            async Task Add(string key, string path, object body, Func<Task<Guid>> find, string? filter = null)
            {
                await Send("POST", path, admin, body);
                var id = await find(); ids[key] = id;
                masters.Add((key, path, id, JsonSerializer.SerializeToNode(body)!.AsObject(), filter ?? "Search=" + tag));
            }
            await Add("route", "/api/routes", new { routeCode = tag, routeName = tag }, () => db.Routes.Where(x => x.RouteCode == tag).Select(x => x.Id).SingleAsync());
            await Add("type", "/api/asset-types", new { typeCode = tag, typeName = tag }, () => db.AssetTypes.Where(x => x.TypeCode == tag).Select(x => x.Id).SingleAsync());
            await Add("component", "/api/component-types", new { componentName = tag, specification = "1m x 2m", defaultUnit = "m²" }, () => db.ComponentTypes.Where(x => x.ComponentName == tag).Select(x => x.Id).SingleAsync());
            await Add("asset", "/api/assets", new { routeId = ids["route"], assetTypeId = ids["type"], sourceCode = tag, assetName = tag }, () => db.Assets.Where(x => x.SourceCode == tag).Select(x => x.Id).SingleAsync(), $"RouteId={ids["route"]}&IsActive=true");
            await Add("membership", "/api/asset-components", new { assetId = ids["asset"], componentTypeId = ids["component"], quantity = 1 }, () => db.AssetComponents.Where(x => x.AssetId == ids["asset"]).Select(x => x.Id).SingleAsync(), $"AssetId={ids["asset"]}&ComponentTypeId={ids["component"]}");
            await Add("period", "/api/maintenance-periods", new { year, quarter = 3, note = tag }, () => db.MaintenancePeriods.Where(x => x.Year == year && x.Quarter == 3).Select(x => x.Id).SingleAsync(), $"Year={year}&Quarter=3&Status=OPEN");
            await Add("action", "/api/repair-actions", new { assetTypeId = ids["type"], actionCode = tag, actionName = tag, defaultUnit = "m²" }, () => db.RepairActions.Where(x => x.ActionCode == tag).Select(x => x.Id).SingleAsync(), $"Search={tag}&AssetTypeId={ids["type"]}&IsActive=true");
            await Add("price", "/api/price-items", new { repairActionId = ids["action"], year, unit = "m²", unitPrice = 120000 }, () => db.PriceItems.Where(x => x.RepairActionId == ids["action"] && x.Year == year).Select(x => x.Id).SingleAsync(), $"RepairActionId={ids["action"]}&Year={year}");
            await Add("document", "/api/documents", new { documentNumber = tag, documentName = tag }, () => db.Documents.Where(x => x.DocumentNumber == tag).Select(x => x.Id).SingleAsync());
            await Add("cause", "/api/damage-causes", new { causeCode = tag, causeName = tag }, () => db.DamageCauses.Where(x => x.CauseCode == tag).Select(x => x.Id).SingleAsync(), $"Search={tag}&IsActive=true");

            foreach (var master in masters)
            {
                var update = (JsonObject)master.Body.DeepClone(); update["isActive"] = true;
                foreach (var role in new[] { admin, user })
                {
                    var list = (await Send("GET", master.Path + "?" + master.Filter, role))!["result"]!;
                    Check(list["totalCount"]!.GetValue<int>() == 1 && list["items"]!.AsArray().Single()!["id"]!.GetValue<Guid>() == master.Id, "Required lookup/filter returned wrong data: " + master.Key);
                    await Send("GET", master.Path + "/" + master.Id, role);
                }
                await Send("GET", master.Path, status: 401);
                await Send("GET", master.Path + "/" + master.Id, status: 401);
                await Send("POST", master.Path, body: master.Body, status: 401);
                await Send("PUT", master.Path + "/" + master.Id, body: update, status: 401);
                // Valid bodies, direct requests and client-supplied role cannot bypass gates.
                var spoof = (JsonObject)update.DeepClone(); spoof["role"] = "ADMIN";
                await Send("POST", master.Path + "?Role=ADMIN", user, spoof, 403);
                await Send("PUT", master.Path + "/" + master.Id + "?Role=ADMIN", user, spoof, 403);
                if (master.Key != "period")
                {
                    await Send("DELETE", master.Path + "/" + master.Id + "?Role=ADMIN", user, status: 403);
                    await Send("DELETE", master.Path + "/" + master.Id, status: 401);
                }
                await Send("PUT", master.Path + "/" + master.Id, admin, update);
                await Send("GET", master.Path + "/" + master.Id, user);
            }
            await Send("PATCH", $"/api/maintenance-periods/{ids["period"]}/status", user, new { status = "LOCKED" }, 403);
            await Send("PATCH", $"/api/maintenance-periods/{ids["period"]}/status", body: new { status = "LOCKED" }, status: 401);
            await Send("DELETE", $"/api/maintenance-periods/{ids["period"]}", user, status: 405); // No DELETE action exists.
            await Send("POST", $"/api/documents/{ids["document"]}/file", user, status: 403);
            await Send("POST", $"/api/documents/{ids["document"]}/file", status: 401);
            // Genuine inactive->active transitions remain ADMIN-only.
            foreach (var master in masters.Where(x => new[] { "route", "type", "component", "asset", "action", "cause" }.Contains(x.Key)))
            {
                var body = (JsonObject)master.Body.DeepClone(); body["isActive"] = false;
                await Send("PUT", master.Path + "/" + master.Id, user, body, 403);
                await Send("DELETE", master.Path + "/" + master.Id, admin);
                var inactive = (await Send("GET", master.Path + "/" + master.Id, admin))!["result"]!;
                Check(!inactive["isActive"]!.GetValue<bool>(), "ADMIN deactivate failed: " + master.Key);
                body["isActive"] = true;
                await Send("PUT", master.Path + "/" + master.Id, user, body, 403);
                await Send("PUT", master.Path + "/" + master.Id, admin, body);
                Check((await Send("GET", master.Path + "/" + master.Id, user))!["result"]!["isActive"]!.GetValue<bool>(), "ADMIN reactivate failed: " + master.Key);
            }

            // Actual USER chain: derive every selected identifier from authorized HTTP lookups.
            async Task<JsonNode> Select(string path) => (await Send("GET", path, user))!["result"]!["items"]!.AsArray().Single()!;
            var route = await Select("/api/routes?Search=" + tag + "&IsActive=true");
            var asset = await Select($"/api/assets?RouteId={route["id"]}&AssetTypeId={ids["type"]}&IsActive=true");
            var component = await Select($"/api/asset-components?AssetId={asset["id"]}");
            var period = await Select($"/api/maintenance-periods?Year={year}&Quarter=3&Status=OPEN");
            var action = await Select($"/api/repair-actions?Search={tag}&AssetTypeId={asset["assetTypeId"]}&IsActive=true");
            var cause = await Select($"/api/damage-causes?Search={tag}&IsActive=true");
            var document = await Select("/api/documents?Search=" + tag);
            var preview = await Select($"/api/price-items?RepairActionId={action["id"]}&Year={period["year"]}");
            Check(preview["unitPrice"]!.GetValue<decimal>() == 120000, "USER price preview failed");
            var record = (await Send("POST", "/api/repair-records", user, new
            {
                periodId = period["id"]!.GetValue<Guid>(), assetId = asset["id"]!.GetValue<Guid>(),
                componentTypeId = component["componentTypeId"]!.GetValue<Guid>(), repairActionId = action["id"]!.GetValue<Guid>(),
                damageCauseId = cause["id"]!.GetValue<Guid>(), documentId = document["id"]!.GetValue<Guid>(), quantity = 2,
                createdBy = Guid.NewGuid(), unitPriceSnapshot = 1, amountSnapshot = 1
            }))!["result"]!["id"]!.GetValue<Guid>();
            var detail = (await Send("GET", "/api/repair-records/" + record, user))!["result"]!;
            Check(detail["createdBy"]!.GetValue<Guid>() == users[0] && detail["amountSnapshot"]!.GetValue<decimal>() == 240000
                && detail["cause"]!.GetValue<string>() == tag && detail["componentTypeId"]!.GetValue<Guid>() == ids["component"], "End-to-end USER record/snapshot failed");
            var summary = (await Send("GET", $"/api/repair-records/report/summary?Year={year}&Quarter=3&RouteId={ids["route"]}", user))!["result"]!;
            Check(summary["totalRecords"]!.GetValue<int>() == 1 && summary["totalAmount"]!.GetValue<decimal>() == 240000, "USER report after creation failed");
            await Send("DELETE", "/api/repair-records/" + record, user);
            foreach (var master in masters.Where(x => new[] { "membership", "price", "document" }.Contains(x.Key)))
                await Send("DELETE", master.Path + "/" + master.Id, admin);
            foreach (var status in new[] { "LOCKED", "OPEN" })
                await Send("PATCH", $"/api/maintenance-periods/{ids["period"]}/status", admin, new { status });
            Console.WriteLine($"PASS: {checks} lookup authorization checks; ADMIN CRUD/lifecycle, USER read-only, filtered Route->Asset->Component, real USER create/report, anonymous and direct-write denial.");
        }
        finally
        {
            // Remove only generated fixture IDs in FK order; no existing business data is touched.
            Guid Id(string key) => ids.GetValueOrDefault(key);
            var asset = Id("asset"); var route = Id("route"); var type = Id("type"); var component = Id("component");
            var membership = Id("membership"); var period = Id("period"); var action = Id("action");
            var price = Id("price"); var document = Id("document"); var cause = Id("cause");
            await db.RepairRecords.Where(x => asset != Guid.Empty && x.AssetId == asset).ExecuteDeleteAsync();
            await db.AssetComponents.Where(x => membership != Guid.Empty && x.Id == membership).ExecuteDeleteAsync();
            await db.PriceItems.Where(x => price != Guid.Empty && x.Id == price).ExecuteDeleteAsync();
            await db.Documents.Where(x => document != Guid.Empty && x.Id == document).ExecuteDeleteAsync();
            await db.DamageCauses.Where(x => cause != Guid.Empty && x.Id == cause).ExecuteDeleteAsync();
            await db.RepairActions.Where(x => action != Guid.Empty && x.Id == action).ExecuteDeleteAsync();
            await db.MaintenancePeriods.Where(x => period != Guid.Empty && x.Id == period).ExecuteDeleteAsync();
            await db.Assets.Where(x => asset != Guid.Empty && x.Id == asset).ExecuteDeleteAsync();
            await db.ComponentTypes.Where(x => component != Guid.Empty && x.Id == component).ExecuteDeleteAsync();
            await db.AssetTypes.Where(x => type != Guid.Empty && x.Id == type).ExecuteDeleteAsync();
            await db.Routes.Where(x => route != Guid.Empty && x.Id == route).ExecuteDeleteAsync();
            await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
            Console.WriteLine("Lookup authorization fixture cleanup completed.");
        }
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

internal static class CorsTests
{
    public static async Task RunAsync()
    {
        var baseUrl = Environment.GetEnvironmentVariable("REPAIR_TEST_URL") ?? "https://localhost:7046";
        using var handler = new HttpClientHandler();
        // Optional development-certificate bypass affects this test client ONLY.
        if (Environment.GetEnvironmentVariable("REPAIR_TEST_SKIP_TLS") == "1")
        {
            if (!new Uri(baseUrl).IsLoopback) throw new Exception("TLS bypass is restricted to loopback tests");
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
        }
        using var http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl) };
        const string origin = "http://localhost:5173";
        var checks = 0;
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
        string Header(HttpResponseMessage response, string name) => response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";
        async Task<HttpResponseMessage> Send(string method, string path, string? requestOrigin = origin, string? token = null, object? body = null, string? preflightMethod = null)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (requestOrigin != null) request.Headers.Add("Origin", requestOrigin);
            if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null) request.Content = JsonContent.Create(body);
            if (preflightMethod != null)
            {
                request.Headers.Add("Access-Control-Request-Method", preflightMethod);
                request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
            }
            return await http.SendAsync(request);
        }
        void Allowed(HttpResponseMessage response)
        {
            Check(Header(response, "Access-Control-Allow-Origin") == origin, "Missing/excessive allowed origin");
            Check(Header(response, "Access-Control-Allow-Credentials") == "true", "Existing credential policy changed");
        }
        foreach (var method in new[] { "GET", "POST", "PUT", "DELETE", "OPTIONS", "PATCH" })
        {
            using var response = await Send("OPTIONS", "/api/Auth/login", preflightMethod: method);
            Check(response.StatusCode == HttpStatusCode.NoContent, "Preflight must succeed without authentication: " + method);
            Allowed(response);
            Check(Header(response, "Access-Control-Allow-Methods").Split(',').Select(x => x.Trim()).Contains(method), "Preflight method missing");
            var headers = Header(response, "Access-Control-Allow-Headers").ToLowerInvariant();
            Check(headers.Contains("authorization") && headers.Contains("content-type"), "Preflight request headers missing");
        }
        using (var response = await Send("OPTIONS", "/api/Auth/login", "http://localhost:5174", preflightMethod: "POST"))
            Check(Header(response, "Access-Control-Allow-Origin") == "", "Unconfigured origin was allowed");
        using (var response = await Send("OPTIONS", "/api/Auth/login", "https://untrusted.example", preflightMethod: "POST"))
            Check(Header(response, "Access-Control-Allow-Origin") == "", "Untrusted origin was allowed");

        var email = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_EMAIL")!;
        var password = Environment.GetEnvironmentVariable("REPAIR_TEST_ADMIN_PASSWORD")!;
        string token;
        using (var response = await Send("POST", "/api/Auth/login", body: new { userEmail = email, password }))
        {
            Check(response.StatusCode == HttpStatusCode.OK, "Login with allowed Origin failed");
            Allowed(response);
            var result = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
            Check(result["isSuccess"]!.GetValue<bool>(), "Login wrapper changed");
            token = result["result"]!["token"]!.GetValue<string>();
        }
        using (var response = await Send("GET", "/api/routes?PageSize=1", token: token))
        {
            Check(response.StatusCode == HttpStatusCode.OK, "Bearer auth regressed");
            Allowed(response);
        }
        foreach (var invalidToken in new string?[] { null, "invalid-token" })
        {
            using var response = await Send("GET", "/api/routes", token: invalidToken);
            Check(response.StatusCode == HttpStatusCode.Unauthorized, "Protected route no longer requires valid auth");
            Allowed(response);
        }
        using (var withOrigin = await Send("POST", "/api/Auth/login", body: new { userEmail = email, password = "invalid-" + Guid.NewGuid() }))
        using (var withoutOrigin = await Send("POST", "/api/Auth/login", requestOrigin: null, body: new { userEmail = email, password = "invalid-" + Guid.NewGuid() }))
        {
            Check(withOrigin.StatusCode == withoutOrigin.StatusCode && !withOrigin.IsSuccessStatusCode, "CORS changed invalid-login behavior");
            Allowed(withOrigin);
            var error = JsonNode.Parse(await withOrigin.Content.ReadAsStringAsync())!;
            Check(!error["isSuccess"]!.GetValue<bool>(), "Invalid credentials accepted");
        }
        using (var response = await Send("GET", "/swagger/v1/swagger.json", requestOrigin: null))
        {
            Check(response.StatusCode == HttpStatusCode.OK, "Swagger JSON unavailable");
            var swagger = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
            Check(swagger["paths"]!["/api/Auth/login"]!["post"] != null, "Swagger login contract missing");
        }
        using (var response = await Send("GET", "/swagger/index.html", requestOrigin: null))
            Check(response.StatusCode == HttpStatusCode.OK, "Swagger UI unavailable");
        Console.WriteLine($"PASS: {checks} CORS/auth/Swagger checks against {baseUrl}; no token values logged.");
    }
}

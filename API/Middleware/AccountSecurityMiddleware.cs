using Application;
using Application.Response;
using System.Net;
using System.Security.Claims;

namespace API.Middleware
{
    public class AccountSecurityMiddleware
    {
        private const string ChangePasswordPath = "/api/Auth/change-password";
        private const string LoginPath = "/api/Auth/login";
        private readonly RequestDelegate _next;

        public AccountSecurityMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IUnitOfWork unitOfWork)
        {
            if (context.User.Identity?.IsAuthenticated != true)
            {
                await _next(context);
                return;
            }

            var userIdValue = context.User.FindFirstValue("UserId")
                ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var tokenVersionValue = context.User.FindFirstValue("TokenVersion");

            if (!Guid.TryParse(userIdValue, out var userId)
                || !int.TryParse(tokenVersionValue, out var tokenVersion))
            {
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.Unauthorized,
                    "Authentication token is invalid.");
                return;
            }

            var account = await unitOfWork.UserAccounts.GetAsync(x => x.Id == userId);
            if (account == null || account.IsDeleted || account.TokenVersion != tokenVersion)
            {
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.Unauthorized,
                    "Authentication token is no longer valid.");
                return;
            }

            if (account.MustChangePassword && IsRestrictedRequest(context.Request))
            {
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.Forbidden,
                    "Password change is required before continuing.");
                return;
            }

            await _next(context);
        }

        private static bool IsRestrictedRequest(HttpRequest request)
        {
            if (request.Path.Equals(ChangePasswordPath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (request.Path.Equals(LoginPath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return HttpMethods.IsPost(request.Method)
                || HttpMethods.IsPut(request.Method)
                || HttpMethods.IsPatch(request.Method)
                || HttpMethods.IsDelete(request.Method);
        }

        private static async Task WriteErrorAsync(
            HttpContext context,
            HttpStatusCode statusCode,
            string message)
        {
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";
            var response = new ApiResponse().SetApiResponse(statusCode, false, message);
            await context.Response.WriteAsJsonAsync(response);
        }
    }
}

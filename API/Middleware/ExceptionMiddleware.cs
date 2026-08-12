using Application.CustomExceptions;
using Application.Response;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Net;

namespace API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public ExceptionMiddleware(
            RequestDelegate next,
            ILogger<ExceptionMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (DbUpdateException ex)
            {
                await HandleDatabaseExceptionAsync(context, ex);
            }
            catch (NotFoundException ex)
            {
                await WriteBusinessErrorAsync(context, HttpStatusCode.NotFound, ex, "Not found.");
            }
            catch (NotMatchException ex)
            {
                await WriteBusinessErrorAsync(context, HttpStatusCode.Conflict, ex, "Request does not match.");
            }
            catch (ConflictException ex)
            {
                await WriteBusinessErrorAsync(context, HttpStatusCode.NotFound, ex, "Conflict occurred.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception while processing request.");
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.InternalServerError,
                    _environment.IsDevelopment()
                        ? $"message: {ex.Message}  detail:  {ex.InnerException?.Message}"
                        : "An unexpected error occurred.");
            }
        }

        private async Task HandleDatabaseExceptionAsync(HttpContext context, DbUpdateException exception)
        {
            var innerMessage = exception.InnerException?.Message ?? string.Empty;

            if (innerMessage.Contains("23503: insert or update on table")
                && innerMessage.Contains("violates foreign key constraint"))
            {
                _logger.LogError(exception, "Foreign key constraint violation.");
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.BadRequest,
                    "Foreign key constraint violation.");
                return;
            }

            if (innerMessage.Contains("23505") && innerMessage.Contains("already exists"))
            {
                _logger.LogError(exception, "Duplicate key value violates unique constraint.");
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.BadRequest,
                    "A record with the same unique value already exists.");
                return;
            }

            if (innerMessage.Contains("23503") && innerMessage.Contains("still referenced"))
            {
                _logger.LogError(exception, "Referenced entity cannot be deleted.");
                await WriteErrorAsync(
                    context,
                    HttpStatusCode.BadRequest,
                    "The record cannot be deleted because it is still referenced.");
                return;
            }

            _logger.LogError(exception, "Database error while processing request.");
            await WriteErrorAsync(
                context,
                HttpStatusCode.InternalServerError,
                _environment.IsDevelopment()
                    ? "Database error: " + exception.Message
                    : "An unexpected error occurred.");
        }

        private async Task WriteBusinessErrorAsync(
            HttpContext context,
            HttpStatusCode statusCode,
            Exception exception,
            string productionMessage)
        {
            _logger.LogError(exception, "Application exception while processing request.");
            var message = _environment.IsDevelopment()
                ? $"message: {exception.Message}  detail:  {exception.InnerException?.Message}"
                : productionMessage;

            await WriteErrorAsync(context, statusCode, message);
        }

        private static async Task WriteErrorAsync(
            HttpContext context,
            HttpStatusCode statusCode,
            string message)
        {
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";
            var response = new ApiResponse().SetApiResponse(statusCode, false, message);
            await context.Response.WriteAsync(JsonConvert.SerializeObject(response));
        }
    }
}

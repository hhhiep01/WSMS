using API.Middleware;
using Application;
using Application.Common;
using Application.Interface;
using Application.MyMapper;
using Application.Response;
using Application.Services;
using Application.Validator.Query;
using AutoMapper;
using Domain;
using FluentValidation.AspNetCore;
using FluentValidation;
using Infrastructure;
using Infrastructure.Services;
using Infrastructure.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration.Get<AppSetting>()
    ?? throw new InvalidOperationException("Application configuration is invalid.");

if (string.IsNullOrWhiteSpace(configuration.SecretToken.Value))
{
    throw new InvalidOperationException("SecretToken:Value must be configured.");
}

if (string.IsNullOrWhiteSpace(configuration.SecretToken.Issuer))
{
    throw new InvalidOperationException("SecretToken:Issuer must be configured.");
}

if (string.IsNullOrWhiteSpace(configuration.SecretToken.Audience))
{
    throw new InvalidOperationException("SecretToken:Audience must be configured.");
}

if (configuration.SecretToken.ExpirationMinutes <= 0)
{
    throw new InvalidOperationException("SecretToken:ExpirationMinutes must be greater than zero.");
}

var allowedCorsOrigins = configuration.Cors.AllowedOrigins
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin.Trim())
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (builder.Environment.IsProduction() && allowedCorsOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins must contain at least one origin in Production.");
}

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                ? error.Exception?.Message
                : error.ErrorMessage)
            .Where(message => !string.IsNullOrWhiteSpace(message));

        var response = new ApiResponse().SetBadRequest(
            message: string.Join("; ", errors));
        return new BadRequestObjectResult(response);
    };
});

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<OrganizationQueryRequestValidator>();
builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection("FileStorage"));

var dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

if (string.IsNullOrWhiteSpace(dbConnectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' must not be empty.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(dbConnectionString);
    options.ConfigureWarnings(warnings =>
        warnings.Ignore(CoreEventId.NavigationBaseIncludeIgnored));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ConfiguredCors", policy => policy
        .WithOrigins(allowedCorsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

builder.Services.AddSwaggerGen(opt =>
{
    opt.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Description = "Standard Authorization (\"bearer {token}\" )",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });
    opt.OperationFilter<SecurityRequirementsOperationFilter>();
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration!.SecretToken.Value)),
            ValidateIssuer = true,
            ValidIssuer = configuration.SecretToken.Issuer,
            ValidateAudience = true,
            ValidAudience = configuration.SecretToken.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddSingleton(configuration!);
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton(provider =>
{
    var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
    var mapperConfiguration = new MapperConfiguration(
        cfg => cfg.AddProfile<MapperConfigurationsProfile>(),
        loggerFactory);

    mapperConfiguration.AssertConfigurationIsValid();
    return mapperConfiguration.CreateMapper();
});
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IUserAccountService, UserAccountService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IEvaluationPeriodService, EvaluationPeriodService>();
builder.Services.AddScoped<IWorkCategoryService, WorkCategoryService>();
builder.Services.AddScoped<IWorkTemplateService, WorkTemplateService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ITaskEvidenceService, TaskEvidenceService>();
builder.Services.AddScoped<ITaskEvaluationService, TaskEvaluationService>();
builder.Services.AddScoped<ICommonCriterionService, CommonCriterionService>();
builder.Services.AddScoped<ISelfEvaluationService, SelfEvaluationService>();
builder.Services.AddScoped<IPeriodResultService, PeriodResultService>();
builder.Services.AddScoped<IPeriodReviewService, PeriodReviewService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();
builder.Services.AddScoped<IPersonalDashboardService, PersonalDashboardService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: true));
        options.JsonSerializerOptions.Converters.Add(new DateTimeConverterWithVietnamTimeZone());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();

    var adminLogger = loggerFactory.CreateLogger("AdminAccountSeeder");
    await AdminAccountSeeder.SeedAsync(dbContext, adminLogger);

    var logger = loggerFactory
        .CreateLogger("CommonCriterionSeeder");
    await CommonCriterionSeeder.SeedAsync(dbContext, logger);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ConfiguredCors");
app.UseMiddleware<ValidationMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseMiddleware<AccountSecurityMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public class DateTimeConverterWithVietnamTimeZone : JsonConverter<DateTime>
{
    private static readonly TimeZoneInfo VietnamTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var dateString = reader.GetString();
            string[] formats =
            [
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd'T'HH:mm:ss",
                "yyyy-MM-dd'T'HH:mm:ssZ",
                "yyyy-MM-dd'T'HH:mm:ss.fffZ",
                "yyyy-MM-dd"
            ];

            if (DateTime.TryParseExact(
                dateString,
                formats,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var dt))
            {
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            }

            if (DateTime.TryParse(dateString, out dt))
            {
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            }

            throw new JsonException($"Invalid date format: {dateString}");
        }

        return DateTime.SpecifyKind(reader.GetDateTime(), DateTimeKind.Utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var vietnamTime = value.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(value, VietnamTimeZone)
            : value;
        writer.WriteStringValue(vietnamTime.ToString("yyyy-MM-dd HH:mm:ss"));
    }
}

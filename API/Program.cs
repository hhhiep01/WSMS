using API;
using API.Middleware;
using Application;
using Application.Common;
using Application.Interface;
using Application.MyMapper;
using Application.Response;
using Application.Services;
using Application.Validator.UserAccount;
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
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var excelSeedCommand = SeedExcelCommand.Parse(args);
var builder = WebApplication.CreateBuilder(excelSeedCommand.HostArguments);

var configuration = builder.Configuration.Get<AppSetting>()
    ?? throw new InvalidOperationException("Application configuration is invalid.");

if (string.IsNullOrWhiteSpace(configuration.SecretToken.Value))
{
    throw new InvalidOperationException("SecretToken:Value must be configured.");
}

if (Encoding.UTF8.GetByteCount(configuration.SecretToken.Value) < 64)
{
    throw new InvalidOperationException(
        "SecretToken:Value must contain at least 64 UTF-8 bytes for HMAC-SHA512.");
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

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: true));
        options.JsonSerializerOptions.Converters.Add(new DateTimeConverterWithVietnamTimeZone());
    });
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
builder.Services.AddValidatorsFromAssemblyContaining<UserRegisterRequestValidator>();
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
    opt.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "IWSMS API",
        Version = "v1",
        Description = "Inland Waterway Signal Management System backend API"
    });
    opt.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Description = "Standard Authorization (\"bearer {token}\" )",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });
    opt.OperationFilter<SecurityRequirementsOperationFilter>();
    opt.OperationFilter<RepairReportOperationFilter>();
    opt.OperationFilter<DamageCauseOperationFilter>();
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
builder.Services.AddScoped<IRouteService, RouteService>();
builder.Services.AddScoped<IAssetTypeService, AssetTypeService>();
builder.Services.AddScoped<IComponentTypeService, ComponentTypeService>();
builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddScoped<IAssetComponentService, AssetComponentService>();
builder.Services.AddScoped<IMaintenancePeriodService, MaintenancePeriodService>();
builder.Services.AddScoped<IRepairActionService, RepairActionService>();
builder.Services.AddScoped<IPriceItemService, PriceItemService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IRepairRecordService, RepairRecordService>();
builder.Services.AddScoped<IRepairReportService, RepairReportService>();
builder.Services.AddScoped<IRepairReportWorkbookWriter, RepairReportWorkbookWriter>();
builder.Services.AddScoped<IDamageCauseService, DamageCauseService>();
builder.Services.AddScoped<IExcelMasterDataSeeder, ExcelMasterDataSeeder>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

if (excelSeedCommand.Requested)
{
    try
    {
        using var seedScope = app.Services.CreateScope();
        var seeder = seedScope.ServiceProvider.GetRequiredService<IExcelMasterDataSeeder>();
        var workbookPath = excelSeedCommand.ResolveWorkbookPath(app.Environment.ContentRootPath);
        var report = await seeder.SeedAsync(new(
            workbookPath,
            SeedExcelCommand.WorksheetName,
            app.Environment.EnvironmentName,
            excelSeedCommand.Reset,
            excelSeedCommand.DryRun));
        SeedExcelCommand.PrintReport(report);
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine("Excel master-data seed failed.");
        Console.Error.WriteLine(exception.Message);
        try
        {
            app.Logger.LogError(exception, "Excel master-data seed failed.");
        }
        catch
        {
            // The CLI error and exit code must survive a failing platform log provider.
        }

        Environment.ExitCode = 1;
    }

    return;
}

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();

    var adminLogger = loggerFactory.CreateLogger("AdminAccountSeeder");
    await AdminAccountSeeder.SeedAsync(dbContext, adminLogger);

}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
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

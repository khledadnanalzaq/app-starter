using AppStarter.Api.Common;
using AppStarter.Infrastructure;
using AppStarter.Infrastructure.Auth;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using AppStarter.Infrastructure.Identity.AuthHelpers;
using AppStarter.Infrastructure.Identity.Config;
using AppStarter.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;

// =====================================================================
// AppStarter.Api: the REST API (JWT). A separate application from the admin panel (AppStarter.Web):
// it can be published on its own server. It shares the database, the services and the uploads folder.
// The database is created and updated by AppStarter.Web: run the panel once first.
// =====================================================================

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Warning()
    .MinimumLevel.Override("AppStarter", LogEventLevel.Information)
    .WriteTo.Console()
    .WriteTo.File(
        path: Path.Combine(Directory.GetCurrentDirectory(), "Logs", "api-log-.txt"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// ---------- Shared with the admin panel: database, AutoMapper, services, files ----------
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

// ---------- Users and roles (Identity without cookies and pages: the API uses tokens) ----------
builder.Services.AddIdentityCore<ApplicationUser>(IdentityOptionsSetup.ConfigureIdentityOptions)
    .AddRoles<ApplicationRole>()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// ---------- Sign in with JWT, and permissions ----------
builder.Services.AddApiServices(builder.Configuration);   // tokens, sign in, account
builder.Services.AddApiJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options => options.AddPermissionPolicies()); // [Authorize(Policy = PermissionNames.Banners.View)]

// ---------- API behaviour ----------
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // A request that fails validation ([Required], [StringLength]...) is answered in OUR shape (ApiResponse), not the default one.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                .Distinct()
                .ToList();

            return new BadRequestObjectResult(ApiResponse.Fail(errors.FirstOrDefault() ?? "Invalid request.", errors));
        };
    });

// "Is the application alive and can it reach its database?" Monitoring tools, Docker and hosting panels call /health.
builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>("database");

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddApiLocalization();
builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiRateLimiting();
builder.Services.AddApiOpenApi();

var app = builder.Build();

// ---------- HTTP pipeline (the order matters) ----------
app.UseExceptionHandler();            // catches the errors of everything below
app.UseHttpsRedirection();
app.UseUploadedFiles();               // "/uploads/..." from the shared uploads folder (read only)
app.UseRequestLocalization();         // language from Accept-Language
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();              // who are you?  (reads the token)
app.UseAuthorization();               // are you allowed?
app.MapControllers();
app.MapHealthChecks("/health");     // answers Healthy / Unhealthy (200 / 503)

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json

    // Two pages to read and try the API; both read the same /openapi/v1.json. Keep the one you like, delete the other.
    app.MapScalarApiReference(options => options.WithTitle("AppStarter API"));  // /scalar/v1 : modern look
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "AppStarter API v1")); // /swagger : the classic Swagger page
}

app.Run();
Log.CloseAndFlush();

// Lets the tests start the API (WebApplicationFactory<Program>): top-level statements hide the Program class.
public partial class Program;

using AppStarter.Web.RateLimiting;
using AppStarter.Web.Localization;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using AppStarter.Infrastructure.Identity.AuthHelpers;
using AppStarter.Infrastructure.Identity.Config;
using AppStarter.Infrastructure.SeedHelpers;
using AppStarter.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Serilog;
using Serilog.Events;

// =====================================================================
// AppStarter.Web: the admin panel (MVC + cookies).
// =====================================================================

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Warning()
    .MinimumLevel.Override("AppStarter", LogEventLevel.Information)
    .WriteTo.Console()
    .WriteTo.File(
        path: Path.Combine(Directory.GetCurrentDirectory(), "Logs", "log-.txt"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        fileSizeLimitBytes: 50 * 1024 * 1024,
        rollOnFileSizeLimit: true)
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// ---------- Shared: database, AutoMapper, services, files (same call in AppStarter.Api) ----------
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

// ---------- Identity + the sign-in cookie ----------
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(IdentityOptionsSetup.ConfigureIdentityOptions)
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromHours(3);
    options.SlidingExpiration = true;
    options.Cookie.Name = "AppStarterAuth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ReturnUrlParameter = "returnUrl";

    // On every request: a user who was deactivated or deleted while signed in is signed out at once.
    options.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal == null)
            return;

        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.GetUserAsync(context.Principal);

        if (user == null || !user.IsActive || user.IsDeleted)
        {
            context.RejectPrincipal();
            // Identity's own cookie scheme ("Identity.Application"), not the plain "Cookies" scheme.
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

// ---------- Authorization ----------
builder.Services.AddAuthorization(options =>
{
    // [Authorize(Policy = PermissionNames.Banners.View)] ...
    options.AddPermissionPolicies();

    // The Admin area: any staff role. End users (role "User") use the API and can't open the panel.
    options.AddPolicy(AreaPolicies.AdminArea, policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(ctx => !ctx.User.IsInRole(RoleNames.User)));
});

// A reset-password link (and any other Identity token) is valid for 1 hour.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));

// ---------- Rate limiting for sign in / forgot password (see RateLimiting/RateLimitSetup.cs) ----------
builder.Services.AddAppRateLimiting();

// ---------- Arabic + English (see Localization/LocalizationSetup.cs) ----------
builder.Services.AddAppLocalization();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---------- Database: apply migrations + seed roles, permissions and the first Super Admin ----------
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

// ---------- HTTP pipeline (the order matters) ----------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles(new StaticFileOptions
{
    // Development only: the browser re-checks JS/CSS on every load, so an edited file shows at once.
    // In production the views add ?v=<hash> (asp-append-version) so a new deployment refreshes them.
    OnPrepareResponse = ctx =>
    {
        if (app.Environment.IsDevelopment())
            ctx.Context.Response.Headers[Microsoft.Net.Http.Headers.HeaderNames.CacheControl] = "no-cache";
    }
});
app.UseUploadedFiles(); // "/uploads/..." from the shared uploads folder

app.UseRequestLocalization(); // picks the language for this request (cookie, then browser)

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.UseStatusCodePagesWithReExecute("/Account/NotFoundPage");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

Log.CloseAndFlush();

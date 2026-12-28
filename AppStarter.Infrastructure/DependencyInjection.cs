using AppStarter.Application.Services.ApplicationRoles;
using AppStarter.Application.Services.ApplicationUsers;
using AppStarter.Application.Services.Banners;
using AppStarter.Application.Services.Categories;
using AppStarter.Application.Services.Dashboards;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Application.Services.Products;
using AppStarter.Application.Services.SiteSettings;
using AppStarter.Application.Services.TimeZoneService;
using AppStarter.Application.Services.UserPermissions;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity.AuthHelpers;
using AppStarter.Infrastructure.Notifications;
using AppStarter.Infrastructure.Services.ApplicationRoles;
using AppStarter.Infrastructure.Services.ApplicationUsers;
using AppStarter.Infrastructure.Services.Banners;
using AppStarter.Infrastructure.Services.Categories;
using AppStarter.Infrastructure.Services.Dashboards;
using AppStarter.Infrastructure.Services.PermissionService;
using AppStarter.Infrastructure.Services.Products;
using AppStarter.Infrastructure.Services.SiteSettings;
using AppStarter.Infrastructure.Services.TimeZoneService;
using AppStarter.Infrastructure.Services.UserPermissions;
using AppStarter.Infrastructure.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Infrastructure
{
    /// <summary>
    /// Everything the admin panel (AppStarter.Web) and the API (AppStarter.Api) share.
    /// Both Program.cs files call builder.Services.AddInfrastructure(...) once.
    /// A new service is registered HERE, so both projects get it.
    /// </summary>
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services,
            IConfiguration configuration, IWebHostEnvironment environment)
        {
            // ---------- Database ----------
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Connection string 'DefaultConnection' is missing in appsettings.json.");

            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

            services.AddHttpContextAccessor();
            services.AddMemoryCache();

            // ---------- AutoMapper: every Profile class in these two projects ----------
            services.AddAutoMapper(cfg => { },
                typeof(Application.AutoMapper.MappingProfile).Assembly,
                typeof(Identity.AutoMapper.IdentityMappingProfile).Assembly);

            // ---------- Permissions (used by [Authorize(Policy = "Banners.View")]) ----------
            services.AddScoped<IAuthorizationHandler, PermissionHandler>();

            // ---------- Email + SMS ----------
            services.AddNotifications(configuration);

            // ---------- Files ----------
            services.AddFileStorage(configuration, environment);

            // ---------- Application services ----------
            services.AddSingleton<ITimeZoneService, TimeZoneService>();
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IApplicationUsersService, ApplicationUsersService>();
            services.AddScoped<IApplicationRolesService, ApplicationRolesService>();
            services.AddScoped<IUserPermissionsService, UserPermissionsService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IBannersService, BannersService>();
            services.AddScoped<ISiteSettingsService, SiteSettingsService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IProductService, ProductService>();


            return services;
        }
    }
}

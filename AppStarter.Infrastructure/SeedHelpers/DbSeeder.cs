using AppStarter.Domain.Models;
﻿using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Infrastructure.SeedHelpers
{
    /// <summary>
    /// Runs on every start-up of the admin panel and is safe to run again and again:
    /// it only adds what is missing (roles, permissions, the first Super Admin).
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var dbContext = services.GetRequiredService<ApplicationDbContext>();

            // Applies any migration that is not in the database yet.
            await dbContext.Database.MigrateAsync();

            await SeedRolesAsync(services);
            await SeedPermissionsAsync(dbContext);
            await GiveSuperAdminAllPermissionsAsync(services, dbContext);
            await SeedSuperAdminUserAsync(services);
            await SeedSiteSettingsAsync(dbContext);
        }

        private static async Task SeedRolesAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

            foreach (var roleName in RoleNames.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
            }
        }

        // Every constant in PermissionNames becomes a row in the Permissions table.
        private static async Task SeedPermissionsAsync(ApplicationDbContext dbContext)
        {
            var existing = await dbContext.Permissions.Select(p => p.Name).ToListAsync();

            foreach (var name in PermissionNames.AllPermissions.Except(existing))
                dbContext.Permissions.Add(new Permission { Name = name });

            await dbContext.SaveChangesAsync();
        }

        private static async Task GiveSuperAdminAllPermissionsAsync(IServiceProvider services, ApplicationDbContext dbContext)
        {
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
            var superAdminRole = await roleManager.FindByNameAsync(RoleNames.SuperAdmin)
                ?? throw new InvalidOperationException("Failed to seed the roles.");

            var givenIds = await dbContext.RolePermissions
                .Where(rp => rp.RoleId == superAdminRole.Id)
                .Select(rp => rp.PermissionId)
                .ToListAsync();

            var missing = await dbContext.Permissions
                .Where(p => !givenIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();

            foreach (var permissionId in missing)
                dbContext.RolePermissions.Add(new RolePermission { RoleId = superAdminRole.Id, PermissionId = permissionId });

            await dbContext.SaveChangesAsync();
        }

        // Each setting in SiteSettingKeys gets a row with its default value (existing values are never changed).
        private static async Task SeedSiteSettingsAsync(ApplicationDbContext dbContext)
        {
            var existing = await dbContext.SiteSettings.Select(s => s.Key).ToListAsync();

            foreach (var definition in SiteSettingKeys.All.Where(d => !existing.Contains(d.Key)))
                dbContext.SiteSettings.Add(new SiteSetting { Key = definition.Key, Value = definition.DefaultValue });

            await dbContext.SaveChangesAsync();
        }

        // The first Super Admin. Email and password come from configuration, NEVER from the code:
        //   development: user-secrets   (dotnet user-secrets set "Seed:SuperAdminPassword" "...")
        //   server:      environment variables Seed__SuperAdminEmail / Seed__SuperAdminPassword
        // An existing account is never touched.
        private static async Task SeedSuperAdminUserAsync(IServiceProvider services)
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();

            var email = configuration["Seed:SuperAdminEmail"]?.Trim();
            var password = configuration["Seed:SuperAdminPassword"];

            var user = string.IsNullOrEmpty(email) ? null : await userManager.FindByNameAsync(email);
            if (user != null)
                return;

            // No settings: fine, as long as a Super Admin already exists.
            if ((await userManager.GetUsersInRoleAsync(RoleNames.SuperAdmin)).Any())
                return;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                throw new InvalidOperationException(
                    "No Super Admin account yet. Set Seed:SuperAdminEmail and Seed:SuperAdminPassword " +
                    "(user-secrets on your machine, environment variables Seed__SuperAdminEmail and " +
                    "Seed__SuperAdminPassword on the server), then start the app again. See README.md.");

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Super Admin",
                Gender = Domain.Enums.Gender.Male,
                EmailConfirmed = true,
                PhoneNumberConfirmed = true,
                IsActive = true,
                DateCreated = DateTime.UtcNow,
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new InvalidOperationException("Failed to create the Super Admin: " +
                    string.Join(", ", created.Errors.Select(e => e.Description)));

            var addedToRole = await userManager.AddToRoleAsync(user, RoleNames.SuperAdmin);
            if (!addedToRole.Succeeded)
                throw new InvalidOperationException("Failed to give the Super Admin its role: " +
                    string.Join(", ", addedToRole.Errors.Select(e => e.Description)));
        }
    }
}

using Microsoft.Extensions.Configuration;
﻿using AppStarter.Application.Services.PermissionService;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;


namespace AppStarter.Infrastructure.Services.PermissionService
{
    public class PermissionService : IPermissionService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;

        private readonly TimeSpan _cacheDuration;

        public PermissionService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IMemoryCache cache,
            IConfiguration configuration)
        {
            // The admin panel and the API are two applications with two separate caches: a permission changed in the panel
            // reaches the API only when its cache expires. So the API sets "Permissions:CacheMinutes" to a short time.
            _cacheDuration = TimeSpan.FromMinutes(configuration.GetValue("Permissions:CacheMinutes", 60));
            _userManager = userManager;
            _context = context;
            _cache = cache;
        }


        public async Task<bool> HasPermissionAsync(ClaimsPrincipal userPrincipal, string permission)
        {
            var userPermissions = await GetPermissionsByUserAsync(userPrincipal);

            return userPermissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
        }

        public async Task<List<string>> GetPermissionsByUserAsync(ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user is null)
                return [];

            var cacheKey = GetCacheKey(user.Id);

            if (_cache.TryGetValue(cacheKey, out List<string>? cachedPermissions))
            {
                return cachedPermissions ?? [];
            }

            var userRoles = await _userManager.GetRolesAsync(user);

            var permissions = await _context.RolePermissions
                .Where(rp => userRoles.Contains(rp.Role.Name!))
                .Select(rp => rp.Permission.Name)
                .Distinct()
                .ToListAsync();

            _cache.Set(cacheKey, permissions, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _cacheDuration
            });

            return permissions;
        }

        public Task InvalidateUserPermissionCacheAsync(int userId)
        {
            _cache.Remove(GetCacheKey(userId));
            return Task.CompletedTask;
        }

        private static string GetCacheKey(int userId) => $"user_permissions_{userId}";
    }
}

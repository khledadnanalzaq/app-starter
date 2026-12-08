using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.SiteSettings;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace AppStarter.Infrastructure.Services.SiteSettings
{
    public class SiteSettingsService : ISiteSettingsService
    {
        private const string CacheKey = "site_settings";

        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<SiteSettingsService> _logger;

        public SiteSettingsService(ApplicationDbContext context, IMemoryCache cache, ILogger<SiteSettingsService> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        public async Task<IReadOnlyDictionary<string, string?>> GetAllAsync()
        {
            var settings = await _cache.GetOrCreateAsync(CacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return await _context.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
            });

            return settings ?? new Dictionary<string, string?>();
        }

        public async Task<string?> GetAsync(string key)
        {
            var all = await GetAllAsync();
            if (all.TryGetValue(key, out var value))
                return value;

            // Not in the database yet: use the default from SiteSettingKeys.
            return SiteSettingKeys.All.FirstOrDefault(d => d.Key == key)?.DefaultValue;
        }

        public async Task<int> GetIntAsync(string key, int fallback)
            => int.TryParse(await GetAsync(key), out var number) ? number : fallback;

        public async Task<OperationResult> UpdateAsync(IDictionary<string, string?> values)
        {
            try
            {
                // Only known keys are saved, and each value is checked against its type.
                foreach (var definition in SiteSettingKeys.All)
                {
                    if (!values.TryGetValue(definition.Key, out var value))
                        continue;

                    value = value?.Trim();
                    var error = Validate(definition, value);
                    if (error != null)
                        return OperationResult.Failure(error);

                    var setting = await _context.SiteSettings.FirstOrDefaultAsync(s => s.Key == definition.Key);
                    if (setting == null)
                    {
                        setting = new Domain.Models.SiteSetting { Key = definition.Key };
                        _context.SiteSettings.Add(setting);
                    }

                    setting.Value = value;
                    setting.DateUpdated = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                _cache.Remove(CacheKey);

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while saving the site settings.");
                return OperationResult.Failure();
            }
        }

        private static string? Validate(SiteSettingDefinition definition, string? value)
        {
            if (string.IsNullOrEmpty(value))
                return definition.InputType == SettingInputType.Number || definition.Key == SiteSettingKeys.SiteName
                    ? string.Format(Global.Required, Global.ResourceManager.GetString(definition.LabelResourceKey) ?? definition.Key)
                    : null;

            var valid = definition.InputType switch
            {
                SettingInputType.Email => new EmailAddressAttribute().IsValid(value),
                SettingInputType.Url => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp),
                SettingInputType.Number => int.TryParse(value, out var n) && n > 0,
                SettingInputType.Phone => value.All(c => char.IsDigit(c) || c is '+' or ' ' or '-'),
                _ => value.Length <= 500,
            };

            return valid
                ? null
                : string.Format(Global.InvalidValue, Global.ResourceManager.GetString(definition.LabelResourceKey) ?? definition.Key);
        }
    }
}

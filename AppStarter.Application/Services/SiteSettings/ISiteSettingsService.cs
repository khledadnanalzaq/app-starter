namespace AppStarter.Application.Services.SiteSettings
{
    /// <summary>
    /// Reads and saves the admin-editable settings (keys are in SiteSettingKeys).
    /// Values are cached in memory, so reading a setting on every page costs nothing;
    /// saving clears the cache.
    /// </summary>
    public interface ISiteSettingsService
    {
        Task<string?> GetAsync(string key);

        Task<int> GetIntAsync(string key, int fallback);

        /// <summary>All settings: key -> value.</summary>
        Task<IReadOnlyDictionary<string, string?>> GetAllAsync();

        Task<OperationResult> UpdateAsync(IDictionary<string, string?> values);
    }
}

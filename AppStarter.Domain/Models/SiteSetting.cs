namespace AppStarter.Domain.Models
{
    /// <summary>
    /// One setting the admin can change from the Settings screen (key/value).
    /// The list of settings, their groups and default values is in SiteSettingKeys.
    /// Settings are never deleted, only updated, so there is no soft delete here.
    /// </summary>
    public class SiteSetting
    {
        public int Id { get; set; }

        public string Key { get; set; } = string.Empty;

        public string? Value { get; set; }

        public DateTime DateUpdated { get; set; } = DateTime.UtcNow;
    }
}

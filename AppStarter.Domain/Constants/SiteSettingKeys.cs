namespace AppStarter.Domain.Constants
{
    /// <summary>
    /// Every setting the admin can change, in ONE list.
    /// To add a setting: add a constant + one line in All. The seeder adds it to the database
    /// and the Settings screen shows it automatically (its label comes from Global.resx: "Setting_" + key with "_" for ".").
    /// Never put secrets here (passwords, API keys): those go to user-secrets / environment variables.
    /// </summary>
    public static class SiteSettingKeys
    {
        // General
        public const string SiteName = "Site.Name";
        public const string SupportEmail = "Site.SupportEmail";
        public const string SupportPhone = "Site.SupportPhone";

        // Social links
        public const string Facebook = "Social.Facebook";
        public const string Instagram = "Social.Instagram";
        public const string X = "Social.X";

        public static readonly IReadOnlyList<SiteSettingDefinition> All =
        [
            new(SiteName,        "General",  SettingInputType.Text,   "AppStarter"),
            new(SupportEmail,    "General",  SettingInputType.Email,  "support@example.com"),
            new(SupportPhone,    "General",  SettingInputType.Phone,  ""),
            new(Facebook,        "Social",   SettingInputType.Url,    ""),
            new(Instagram,       "Social",   SettingInputType.Url,    ""),
            new(X,               "Social",   SettingInputType.Url,    ""),
        ];
    }

    public enum SettingInputType { Text, Email, Phone, Url, Number }

    /// <param name="Key">The key stored in the database.</param>
    /// <param name="Group">The section of the Settings screen it appears in.</param>
    /// <param name="InputType">Which input the screen shows (and how the value is validated).</param>
    /// <param name="DefaultValue">The value seeded the first time.</param>
    public record SiteSettingDefinition(string Key, string Group, SettingInputType InputType, string DefaultValue)
    {
        // "Site.Name" -> "Setting_Site_Name" (the resource key of its label)
        public string LabelResourceKey => "Setting_" + Key.Replace('.', '_');

        // "Site.Name" -> "SettingHint_Site_Name" (the resource key of the example text shown inside the empty input)
        public string HintResourceKey => "SettingHint_" + Key.Replace('.', '_');
    }
}

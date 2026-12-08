using AppStarter.Application.Services;
using AppStarter.Application.Services.SiteSettings;
using AppStarter.Domain.Constants;
using AppStarter.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Tests.Services;

public class SiteSettingsServiceTests : IDisposable
{
    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    private async Task<OperationResult> UpdateAsync(params (string Key, string? Value)[] values)
    {
        using var scope = _app.NewScope();
        return await scope.ServiceProvider.GetRequiredService<ISiteSettingsService>()
            .UpdateAsync(values.ToDictionary(v => v.Key, v => v.Value));
    }

    private async Task<string?> GetAsync(string key)
    {
        using var scope = _app.NewScope();
        return await scope.ServiceProvider.GetRequiredService<ISiteSettingsService>().GetAsync(key);
    }

    [Fact]
    public async Task Get_NothingSavedYet_ReturnsTheDefaultFromSiteSettingKeys()
        => Assert.Equal("AppStarter", await GetAsync(SiteSettingKeys.SiteName));

    [Fact]
    public async Task Update_ThenGet_ReturnsTheNewValue()
    {
        var result = await UpdateAsync((SiteSettingKeys.SiteName, "  My Company  "));

        Assert.True(result.Success);
        Assert.Equal("My Company", await GetAsync(SiteSettingKeys.SiteName));   // trimmed
    }

    [Fact]
    public async Task Update_Twice_UpdatesTheSameRow_NoDuplicateKeys()
    {
        await UpdateAsync((SiteSettingKeys.SiteName, "One"));
        await UpdateAsync((SiteSettingKeys.SiteName, "Two"));

        var rows = await _app.WithDbAsync(db => db.SiteSettings.Where(s => s.Key == SiteSettingKeys.SiteName).CountAsync());
        Assert.Equal(1, rows);
        Assert.Equal("Two", await GetAsync(SiteSettingKeys.SiteName));
    }

    [Theory]
    [InlineData(SiteSettingKeys.SupportEmail, "not-an-email")]
    [InlineData(SiteSettingKeys.Facebook, "not a url")]
    [InlineData(SiteSettingKeys.Facebook, "javascript:alert(1)")]    // only http / https links
    [InlineData(SiteSettingKeys.SupportPhone, "call me maybe")]
    [InlineData(SiteSettingKeys.SiteName, "")]                       // the site name is required
    public async Task Update_InvalidValue_IsRefused_AndNothingIsSaved(string key, string value)
    {
        var result = await UpdateAsync((key, value));

        Assert.False(result.Success);
        Assert.Empty(await _app.WithDbAsync(db => db.SiteSettings.ToListAsync()));
    }

    [Theory]
    [InlineData(SiteSettingKeys.SupportEmail, "help@example.com")]
    [InlineData(SiteSettingKeys.Facebook, "https://facebook.com/mycompany")]
    [InlineData(SiteSettingKeys.SupportPhone, "+970 59-123-4567")]
    [InlineData(SiteSettingKeys.Instagram, "")]                      // optional: may be empty
    public async Task Update_ValidValue_IsSaved(string key, string value)
        => Assert.True((await UpdateAsync((key, value))).Success);

    [Fact]
    public async Task Update_UnknownKey_IsIgnored_NotSaved()
    {
        var result = await UpdateAsync(("Hacker.Key", "value"));

        Assert.True(result.Success);
        Assert.Empty(await _app.WithDbAsync(db => db.SiteSettings.ToListAsync()));
    }

    [Fact]
    public async Task Get_IsCached_AndSavingClearsTheCache()
    {
        // The same service instance (one scope) reads twice: the first read fills the cache.
        using var scope = _app.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<ISiteSettingsService>();
        Assert.Equal("AppStarter", await service.GetAsync(SiteSettingKeys.SiteName));

        // Change the database behind the service's back: the cached value is still served.
        await _app.WithDbAsync(async db =>
        {
            db.SiteSettings.Add(new Domain.Models.SiteSetting { Key = SiteSettingKeys.SiteName, Value = "Changed in the database" });
            await db.SaveChangesAsync();
            return 0;
        });
        Assert.Equal("AppStarter", await service.GetAsync(SiteSettingKeys.SiteName));

        // Saving through the service clears the cache, so the next read is fresh.
        await service.UpdateAsync(new Dictionary<string, string?> { [SiteSettingKeys.SiteName] = "Saved by the service" });
        Assert.Equal("Saved by the service", await service.GetAsync(SiteSettingKeys.SiteName));
    }
}

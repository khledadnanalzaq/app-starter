using AppStarter.Infrastructure.Services.TimeZoneService;
using Microsoft.Extensions.Configuration;

namespace AppStarter.Tests.Unit;

public class TimeZoneServiceTests
{
    // Asia/Riyadh is UTC+3 all year (no summer time), so the expected values never change.
    private static TimeZoneService Create(string? zoneId)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["App:TimeZoneId"] = zoneId })
            .Build();

        return new TimeZoneService(config);
    }

    [Fact]
    public void ToLocalTime_UsesTheConfiguredZone()
    {
        var local = Create("Asia/Riyadh").ToLocalTime(new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc));

        Assert.Equal(new DateTime(2026, 6, 1, 13, 0, 0), local);
    }

    [Fact]
    public void ToUtc_IsTheOppositeOfToLocalTime()
    {
        var service = Create("Asia/Riyadh");
        var utc = new DateTime(2026, 1, 15, 8, 30, 0, DateTimeKind.Utc);

        Assert.Equal(utc, service.ToUtc(service.ToLocalTime(utc)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NoZoneConfigured_FallsBackToUtc(string? zoneId)
    {
        var utc = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal(new DateTime(2026, 6, 1, 10, 0, 0), Create(zoneId).ToLocalTime(utc));
    }

    [Fact]
    public void WrongZoneId_StopsTheApplication()
        => Assert.Throws<TimeZoneNotFoundException>(() => Create("Mars/Olympus"));

    [Fact]
    public void GetUtcNow_IsUtc()
        => Assert.Equal(DateTimeKind.Utc, Create("Asia/Riyadh").GetUtcNow().Kind);
}

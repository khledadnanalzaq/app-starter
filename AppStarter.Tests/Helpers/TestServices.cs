using AppStarter.Application.Services.Auth;
using AppStarter.Application.Services.Banners;
using AppStarter.Application.Services.FileService;
using AppStarter.Application.Services.SiteSettings;
using AppStarter.Infrastructure.Auth;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using AppStarter.Infrastructure.Services.Auth;
using AppStarter.Infrastructure.Services.Banners;
using AppStarter.Infrastructure.Services.SiteSettings;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AppStarter.Tests.Helpers;

/// <summary>
/// A tiny application for service tests: the REAL services on a REAL (but in-memory) database.
/// Why SQLite and not EF's "InMemory" provider? SQLite is a real relational database: it enforces keys and indexes
/// and runs the same LINQ (ExecuteUpdate, ExecuteDelete...) that the services use. The InMemory provider can't.
/// The database lives as long as the connection is open, so each test class instance gets a fresh, empty one.
/// </summary>
public sealed class TestServices : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public FakeFileService Files { get; } = new();

    public TestServices()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();

        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(_connection));

        services.AddAutoMapper(cfg => { },
            typeof(Application.AutoMapper.MappingProfile).Assembly,
            typeof(Infrastructure.Identity.AutoMapper.IdentityMappingProfile).Assembly);

        services.AddIdentityCore<ApplicationUser>(Infrastructure.Identity.Config.IdentityOptionsSetup.ConfigureIdentityOptions)
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddSingleton<IFileService>(Files);
        services.AddScoped<IBannersService, BannersService>();
        services.AddScoped<ISiteSettingsService, SiteSettingsService>();

        services.AddSingleton(Options.Create(new JwtOptions
        {
            Issuer = "test",
            Audience = "test",
            SecretKey = new string('s', 40),
        }));
        services.AddSingleton<JwtTokenFactory>();
        services.AddScoped<IAuthService, AuthService>();

        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreated();
    }

    /// <summary>One scope = one web request. Use a new scope when you want "a second request".</summary>
    public IServiceScope NewScope() => _provider.CreateScope();

    /// <summary>Runs something with the database directly (to prepare data or to check what was really saved).</summary>
    public async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = _provider.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    /// <summary>The seeder of the admin panel creates the roles; the tests that need them call this.</summary>
    public async Task SeedRolesAsync()
    {
        using var scope = _provider.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var name in RoleNames.All)
            await roles.CreateAsync(new ApplicationRole { Name = name });
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }
}

/// <summary>Instead of writing files to a disk, it remembers what it was asked to delete.</summary>
public class FakeFileService : IFileService
{
    public List<string> Deleted { get; } = [];

    public Task<string> SaveFileAsync(IFormFile file, string folder)
        => Task.FromResult($"{UploadPaths.RequestPath}/{folder}/{Guid.NewGuid():N}.png");

    public bool DeleteFile(string? webPath)
    {
        if (webPath != null) Deleted.Add(webPath);
        return true;
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AppStarter.Application.Services.Notifications;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Models;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppStarter.Tests.Api;

/// <summary>
/// Starts the REAL API (AppStarter.Api, same Program.cs, same controllers, same JWT, same rate limiter) inside the test
/// process, and talks to it with a HttpClient, exactly like a mobile app would. Only three things are swapped:
///   1. SQL Server  -> SQLite in memory (no server to install, every run starts empty)
///   2. the e-mail sender -> a fake that remembers the e-mails (so a test can read the reset code)
///   3. the uploads folder -> a temporary folder
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Passw0rd1";
    public const string AdminEmail = "admin@example.com";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public string UploadsRoot { get; } = Path.Combine(Path.GetTempPath(), "AppStarterTests-" + Guid.NewGuid().ToString("N"));
    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:SecretKey", "test-secret-key-that-is-long-enough-1234567890");
        builder.UseSetting("FileStorage:RootPath", UploadsRoot);

        builder.ConfigureServices(services =>
        {
            // 1. Replace SQL Server by SQLite: remove every registration that belongs to the DbContext, then add it again.
            var old = services.Where(d => d.ServiceType == typeof(DbContextOptions)
                                          || (d.ServiceType.IsGenericType && d.ServiceType.GenericTypeArguments.Contains(typeof(ApplicationDbContext))))
                              .ToList();
            foreach (var descriptor in old)
                services.Remove(descriptor);
            services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(_connection));

            // 2. A fake e-mail sender.
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);

            // 3. Rate limiting counts calls per IP address, and every test client would be the same "unknown" IP.
            //    Each test client sends its own fake address in a header, so tests don't use up each other's calls.
            services.AddTransient<IStartupFilter, TestIpStartupFilter>();
        });
    }

    // ---------------------------------------------------------------- start-up: the database and the first data

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        // The same things the admin panel's seeder creates: roles, permissions, and a user who may manage banners.
        var roles = sp.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var name in RoleNames.All)
            await roles.CreateAsync(new ApplicationRole { Name = name });

        foreach (var name in PermissionNames.AllPermissions)
            db.Permissions.Add(new Permission { Name = name });
        await db.SaveChangesAsync();

        var adminRole = await roles.FindByNameAsync(RoleNames.Admin);
        foreach (var permission in await db.Permissions.ToListAsync())
            db.RolePermissions.Add(new RolePermission { RoleId = adminRole!.Id, PermissionId = permission.Id });
        await db.SaveChangesAsync();

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = new ApplicationUser { UserName = AdminEmail, Email = AdminEmail, FullName = "Test Admin", IsActive = true };
        Assert.True((await users.CreateAsync(admin, Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(admin, RoleNames.Admin)).Succeeded);
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            try { Directory.Delete(UploadsRoot, recursive: true); } catch (IOException) { /* a temp folder: not worth failing for */ }
        }
    }

    // ---------------------------------------------------------------- helpers for the tests

    /// <summary>A client that behaves like one phone: its own (fake) IP address, so the rate limiter counts it alone.</summary>
    public HttpClient NewClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var n = Guid.NewGuid().ToByteArray();
        client.DefaultRequestHeaders.Add(TestIpStartupFilter.Header, $"10.{n[0]}.{n[1]}.{n[2]}");
        return client;
    }

    /// <summary>Signs in through the API and returns a client that already sends the token.</summary>
    public async Task<(HttpClient Client, JsonElement Auth)> SignedInClientAsync(string email, string password = Password)
    {
        var client = NewClient();
        var reply = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password });
        Assert.Equal(HttpStatusCode.OK, reply.Status);

        var auth = reply.Data;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        return (client, auth);
    }

    public Task<(HttpClient Client, JsonElement Auth)> SignedInAdminAsync() => SignedInClientAsync(AdminEmail);

    /// <summary>Creates a normal user (role "User") through the public register endpoint.</summary>
    public async Task<(HttpClient Client, JsonElement Auth, string Email)> RegisteredUserAsync(string? phone = null)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var client = NewClient();
        var reply = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { fullName = "Test User", email, password = Password, phoneNumber = phone });
        Assert.Equal(HttpStatusCode.Created, reply.Status);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reply.Data.GetProperty("accessToken").GetString());
        return (client, reply.Data, email);
    }

    /// <summary>Puts a banner straight into the database (to prepare a situation quickly).</summary>
    public async Task<int> SeedBannerAsync(string title, bool isActive = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var banner = new Banner { Title = title, BannerImage = "/uploads/banners/seed.png", IsActive = isActive };
        db.Banners.Add(banner);
        await db.SaveChangesAsync();
        return banner.Id;
    }

    /// <summary>Uploads a small real PNG through the API, as the app does before creating a banner. Returns the path.</summary>
    public static async Task<string> UploadPngAsync(HttpClient client, string url = "/api/banners/image")
    {
        var reply = await client.SendFileAsync(HttpMethod.Post, url, "picture.png", TinyPng);
        Assert.Equal(HttpStatusCode.OK, reply.Status);
        return reply.Data.GetProperty("path").GetString()!;
    }

    // The first bytes of a PNG file are all the validator needs to see.
    public static readonly byte[] TinyPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0, 0, 0];
}

/// <summary>Sets the caller's IP address from a header (tests only).</summary>
public class TestIpStartupFilter : IStartupFilter
{
    public const string Header = "X-Test-Ip";

    public Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> Configure(Action<Microsoft.AspNetCore.Builder.IApplicationBuilder> next)
        => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.TryGetValue(Header, out var value) && IPAddress.TryParse(value, out var ip))
                    context.Connection.RemoteIpAddress = ip;
                return nextMiddleware(context);
            });
            next(app);
        };
}

public class FakeEmailSender : IEmailSender
{
    private readonly List<(string To, string Subject, string Body)> _sent = [];

    public Task<bool> SendAsync(string toEmail, string subject, string htmlBody)
    {
        lock (_sent) _sent.Add((toEmail, subject, htmlBody));
        return Task.FromResult(true);
    }

    public IReadOnlyList<(string To, string Subject, string Body)> To(string email)
    {
        lock (_sent) return _sent.Where(m => m.To.Equals(email, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}

/// <summary>What the API answered: the status code, and the JSON body when there is one.</summary>
public record ApiReply(HttpStatusCode Status, JsonElement Body, HttpResponseMessage Raw)
{
    public bool Success => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("success", out var s) && s.GetBoolean();

    /// <summary>The "data" part of { success, data, message, errors }.</summary>
    public JsonElement Data => Body.GetProperty("data");

    public string? Message => Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("message", out var m) ? m.GetString() : null;
}

public static class HttpClientExtensions
{
    public static async Task<ApiReply> GetApiAsync(this HttpClient client, string url)
        => await ReadAsync(await client.GetAsync(url));

    public static async Task<ApiReply> SendJsonAsync(this HttpClient client, HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null)
            request.Content = JsonContent.Create(body);
        return await ReadAsync(await client.SendAsync(request));
    }

    public static async Task<ApiReply> SendFileAsync(this HttpClient client, HttpMethod method, string url, string fileName, byte[] bytes)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);

        using var request = new HttpRequestMessage(method, url) { Content = form };
        return await ReadAsync(await client.SendAsync(request));
    }

    private static async Task<ApiReply> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        var body = string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
        return new ApiReply(response.StatusCode, body, response);
    }
}

using System.Net;
using System.Net.Http.Headers;
using AppStarter.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Tests.Api;

/// <summary>The sign-in story, told through HTTP: register, login, refresh, logout, change password.</summary>
[Collection(ApiCollection.Name)]
public class AuthApiTests(ApiFactory factory)
{
    private static string Email() => $"user-{Guid.NewGuid():N}@example.com";

    // ---------------------------------------------------------------- register

    [Fact]
    public async Task Register_Is201_WithTokensAndTheUserRole()
    {
        var email = Email();

        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { fullName = "Ali", email, password = ApiFactory.Password });

        Assert.Equal(HttpStatusCode.Created, reply.Status);
        Assert.True(reply.Success);
        Assert.False(string.IsNullOrEmpty(reply.Data.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(reply.Data.GetProperty("refreshToken").GetString()));
        Assert.Equal(email, reply.Data.GetProperty("user").GetProperty("email").GetString());
        Assert.Equal("User", reply.Data.GetProperty("user").GetProperty("roles")[0].GetString());
    }

    [Fact]
    public async Task Register_TheSameEmailTwice_Is409()
    {
        var email = Email();
        var body = new { fullName = "Ali", email, password = ApiFactory.Password };
        await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register", body);

        var second = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register", body);

        Assert.Equal(HttpStatusCode.Conflict, second.Status);
    }

    [Theory]
    [InlineData("", "ali@example.com", "Passw0rd1")]        // no name
    [InlineData("Ali", "not-an-email", "Passw0rd1")]        // bad email
    [InlineData("Ali", "ali@example.com", "")]              // no password
    public async Task Register_InvalidBody_Is400_WithTheListOfErrors(string name, string email, string password)
    {
        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { fullName = name, email, password });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        Assert.False(reply.Success);
        Assert.NotEmpty(reply.Body.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task Register_WeakPassword_Is400()
    {
        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { fullName = "Ali", email = Email(), password = "abc" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task Register_DoesNotLetTheCallerChooseTheirRole()
    {
        // Extra fields in the body are simply ignored: nobody can register as "Admin".
        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { fullName = "Eve", email = Email(), password = ApiFactory.Password, roles = new[] { "Admin" }, role = "Admin" });

        Assert.Equal(["User"], reply.Data.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    // ---------------------------------------------------------------- login

    [Fact]
    public async Task Login_WithTheRightPassword_Is200_AndTheTokenOpensProtectedEndpoints()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();

        var (client, auth) = await factory.SignedInClientAsync(email);
        var me = await client.GetApiAsync("/api/account/me");

        Assert.Equal(HttpStatusCode.OK, me.Status);
        Assert.Equal(email, me.Data.GetProperty("email").GetString());
        Assert.NotEqual(default, auth.GetProperty("accessTokenExpiresAtUtc").GetDateTime());
    }

    [Fact]
    public async Task Login_WrongPassword_Is401()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();

        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { userName = email, password = "WrongPassword1" });

        Assert.Equal(HttpStatusCode.Unauthorized, reply.Status);
    }

    [Fact]
    public async Task Login_WithoutBody_Is400()
        => Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { })).Status);

    [Fact]
    public async Task ADeactivatedUser_IsLockedOutAtOnce_EvenWithAValidToken()
    {
        var (client, _, email) = await factory.RegisteredUserAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetApiAsync("/api/account/me")).Status);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Users.Where(u => u.Email == email).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync("/api/account/me")).Status);
    }

    // ---------------------------------------------------------------- refresh

    [Fact]
    public async Task Refresh_GivesANewPair_AndTheOldRefreshTokenStopsWorking()
    {
        var (client, auth, _) = await factory.RegisteredUserAsync();
        var oldRefresh = auth.GetProperty("refreshToken").GetString();

        var refreshed = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = oldRefresh });
        var again = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = oldRefresh });

        Assert.Equal(HttpStatusCode.OK, refreshed.Status);
        Assert.NotEqual(oldRefresh, refreshed.Data.GetProperty("refreshToken").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, again.Status);
    }

    [Fact]
    public async Task Refresh_ThenReusingTheOldToken_AlsoKillsTheNewOne()
    {
        var (client, auth, _) = await factory.RegisteredUserAsync();
        var first = auth.GetProperty("refreshToken").GetString();
        var second = (await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = first }))
            .Data.GetProperty("refreshToken").GetString();

        await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = first });   // the replay
        var newest = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = second });

        Assert.Equal(HttpStatusCode.Unauthorized, newest.Status);
    }

    [Fact]
    public async Task Refresh_WithAnAccessTokenOrGarbage_Is401()
    {
        var (client, auth, _) = await factory.RegisteredUserAsync();

        var reply = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh",
            new { refreshToken = auth.GetProperty("accessToken").GetString() });

        Assert.Equal(HttpStatusCode.Unauthorized, reply.Status);
    }

    // ---------------------------------------------------------------- logout

    [Fact]
    public async Task Logout_ClosesThatDevice_AndLogoutAllClosesTheAccessTokensToo()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();
        var (phone, phoneAuth) = await factory.SignedInClientAsync(email);
        var (laptop, laptopAuth) = await factory.SignedInClientAsync(email);

        // Sign out the phone: its refresh token dies, the laptop is fine.
        await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/logout", new { refreshToken = phoneAuth.GetProperty("refreshToken").GetString() });
        var laptopRefresh = await laptop.SendJsonAsync(HttpMethod.Post, "/api/auth/refresh", new { refreshToken = laptopAuth.GetProperty("refreshToken").GetString() });
        Assert.Equal(HttpStatusCode.OK, laptopRefresh.Status);

        // "Sign out everywhere": even the access token that was still valid for minutes stops working at once.
        Assert.Equal(HttpStatusCode.OK, (await laptop.GetApiAsync("/api/account/me")).Status);
        Assert.Equal(HttpStatusCode.OK, (await laptop.SendJsonAsync(HttpMethod.Post, "/api/auth/logout-all")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetApiAsync("/api/account/me")).Status);
    }

    [Fact]
    public async Task LogoutAll_WithoutSigningIn_Is401()
        => Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/logout-all")).Status);

    // ---------------------------------------------------------------- change password

    [Fact]
    public async Task ChangePassword_KillsTheOldAccessToken_AndGivesAWorkingNewOne()
    {
        var (client, _, email) = await factory.RegisteredUserAsync();

        var changed = await client.SendJsonAsync(HttpMethod.Put, "/api/account/password",
            new { currentPassword = ApiFactory.Password, newPassword = "NewPassw0rd2" });

        Assert.Equal(HttpStatusCode.OK, changed.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync("/api/account/me")).Status);   // the old token is dead

        var newToken = changed.Data.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetApiAsync("/api/account/me")).Status);

        // And the new password is the one that works.
        var oldLogin = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password = ApiFactory.Password });
        var newLogin = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password = "NewPassw0rd2" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.Status);
        Assert.Equal(HttpStatusCode.OK, newLogin.Status);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Is400()
    {
        var (client, _, _) = await factory.RegisteredUserAsync();

        var reply = await client.SendJsonAsync(HttpMethod.Put, "/api/account/password",
            new { currentPassword = "Wrong1234", newPassword = "NewPassw0rd2" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }
}

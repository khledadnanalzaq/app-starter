using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Auth;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.Auth;
using AppStarter.Infrastructure.Identity;
using AppStarter.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Tests.Services;

/// <summary>The rules of sign in: register, login, refresh-token rotation, logout, lockout, change password.</summary>
public class AuthServiceTests : IAsyncLifetime, IDisposable
{
    private const string Password = "Passw0rd1";
    private static readonly ClientInfo Phone = new("10.0.0.1", "TestPhone/1.0");

    private readonly TestServices _app = new();

    public async Task InitializeAsync() => await _app.SeedRolesAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _app.Dispose();

    // Each call = a new scope = a new "request", like the real API.
    private async Task<T> UseAuthAsync<T>(Func<IAuthService, Task<T>> action)
    {
        using var scope = _app.NewScope();
        return await action(scope.ServiceProvider.GetRequiredService<IAuthService>());
    }

    private Task<OperationResult<AuthResponseDto>> RegisterAsync(string email = "ali@example.com", string? phone = null)
        => UseAuthAsync(s => s.RegisterAsync(new RegisterDto { FullName = "Ali Test", Email = email, Password = Password, PhoneNumber = phone }, Phone));

    private Task<OperationResult<AuthResponseDto>> LoginAsync(string userName = "ali@example.com", string password = Password)
        => UseAuthAsync(s => s.LoginAsync(new LoginDto { UserName = userName, Password = password }, Phone));

    // ---------------------------------------------------------------- Register

    [Fact]
    public async Task Register_CreatesAnAccountWithTheUserRole_AndSignsItIn()
    {
        var result = await RegisterAsync("Ali@Example.com");

        Assert.True(result.Success);
        var auth = result.Data!;
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.False(string.IsNullOrEmpty(auth.RefreshToken));
        Assert.Equal("ali@example.com", auth.User.Email);               // lower-cased
        Assert.Equal([RoleNames.User], auth.User.Roles);
    }

    [Fact]
    public async Task Register_StoresOnlyTheHashOfTheRefreshToken()
    {
        var auth = (await RegisterAsync()).Data!;

        var hashes = await _app.WithDbAsync(db => db.RefreshTokens.Select(t => t.TokenHash).ToListAsync());

        Assert.Single(hashes);
        Assert.DoesNotContain(auth.RefreshToken, hashes);
        Assert.Equal(JwtTokenFactory.Hash(auth.RefreshToken), hashes[0]);
    }

    [Fact]
    public async Task Register_SameEmailTwice_IsAConflict()
    {
        await RegisterAsync("ali@example.com");

        var second = await RegisterAsync("ALI@example.com");

        Assert.Equal(OperationStatus.Conflict, second.Status);
    }

    [Fact]
    public async Task Register_SamePhoneTwice_IsAConflict()
    {
        await RegisterAsync("a@example.com", "+970591234567");

        var second = await RegisterAsync("b@example.com", "0097059 123 4567");   // the same number, written differently

        Assert.Equal(OperationStatus.Conflict, second.Status);
    }

    [Fact]
    public async Task Register_BadPhone_IsRefused()
        => Assert.False((await RegisterAsync(phone: "abc")).Success);

    [Fact]
    public async Task Register_WeakPassword_IsRefused_AndNoAccountIsCreated()
    {
        var result = await UseAuthAsync(s => s.RegisterAsync(
            new RegisterDto { FullName = "Ali", Email = "ali@example.com", Password = "abc" }, Phone));

        Assert.False(result.Success);
        Assert.Empty(await _app.WithDbAsync(db => db.Users.ToListAsync()));
    }

    // ---------------------------------------------------------------- Login

    [Fact]
    public async Task Login_RightPassword_Succeeds_WithEmailOrUserName()
    {
        await RegisterAsync();

        Assert.True((await LoginAsync("ali@example.com")).Success);
        Assert.True((await LoginAsync("ALI@example.com")).Success);
    }

    [Theory]
    [InlineData("ali@example.com", "WrongPassword1")]    // wrong password
    [InlineData("nobody@example.com", Password)]         // no such account
    public async Task Login_Failure_GivesTheSameAnswerWhateverTheReason(string user, string password)
    {
        await RegisterAsync();

        var result = await LoginAsync(user, password);

        // The caller must not be able to learn which accounts exist.
        Assert.Equal(OperationStatus.Unauthorized, result.Status);
        var reference = await LoginAsync("nobody@example.com", "x");
        Assert.Equal(reference.Message, result.Message);
    }

    [Fact]
    public async Task Login_DeactivatedAccount_IsRefused()
    {
        await RegisterAsync();
        await _app.WithDbAsync(async db =>
        {
            db.Users.Single().IsActive = false;
            await db.SaveChangesAsync();
            return 0;
        });

        Assert.Equal(OperationStatus.Unauthorized, (await LoginAsync()).Status);
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_TheAccountIsLocked_EvenWithTheRightPassword()
    {
        await RegisterAsync();
        // The lockout is created by the Identity defaults (5 failed attempts) once the user allows it:
        await _app.WithDbAsync(async db =>
        {
            db.Users.Single().LockoutEnabled = true;
            await db.SaveChangesAsync();
            return 0;
        });

        for (var i = 0; i < 5; i++)
            await LoginAsync(password: "WrongPassword1");

        var result = await LoginAsync(password: Password);

        Assert.Equal(OperationStatus.Unauthorized, result.Status);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task Login_GivesEachDeviceItsOwnRefreshToken()
    {
        await RegisterAsync();

        var phone = (await LoginAsync()).Data!;
        var laptop = (await LoginAsync()).Data!;

        Assert.NotEqual(phone.RefreshToken, laptop.RefreshToken);
        Assert.True((await UseAuthAsync(s => s.RefreshAsync(phone.RefreshToken, Phone))).Success);
        Assert.True((await UseAuthAsync(s => s.RefreshAsync(laptop.RefreshToken, Phone))).Success);
    }

    // ---------------------------------------------------------------- Refresh (rotation)

    [Fact]
    public async Task Refresh_GivesANewPair_AndUsesUpTheOldRefreshToken()
    {
        var first = (await RegisterAsync()).Data!;

        var second = await UseAuthAsync(s => s.RefreshAsync(first.RefreshToken, Phone));

        Assert.True(second.Success);
        Assert.NotEqual(first.RefreshToken, second.Data!.RefreshToken);
        Assert.NotEqual(first.AccessToken, second.Data.AccessToken);

        var old = await _app.WithDbAsync(db => db.RefreshTokens.SingleAsync(t => t.TokenHash == JwtTokenFactory.Hash(first.RefreshToken)));
        Assert.NotNull(old.RevokedAtUtc);
        Assert.Equal(JwtTokenFactory.Hash(second.Data.RefreshToken), old.ReplacedByTokenHash);
    }

    [Fact]
    public async Task Refresh_ReusingAnOldToken_ClosesEverySessionOfThatUser()
    {
        var first = (await RegisterAsync()).Data!;
        var second = (await UseAuthAsync(s => s.RefreshAsync(first.RefreshToken, Phone))).Data!;

        // Somebody presents the token that was already used: a thief, or a bug. Both sessions die.
        var reuse = await UseAuthAsync(s => s.RefreshAsync(first.RefreshToken, Phone));
        var newestStillValid = await UseAuthAsync(s => s.RefreshAsync(second.RefreshToken, Phone));

        Assert.Equal(OperationStatus.Unauthorized, reuse.Status);
        Assert.Equal(OperationStatus.Unauthorized, newestStillValid.Status);
    }

    [Theory]
    [InlineData("not-a-real-token")]
    [InlineData("")]
    public async Task Refresh_UnknownToken_IsUnauthorized(string token)
        => Assert.Equal(OperationStatus.Unauthorized, (await UseAuthAsync(s => s.RefreshAsync(token, Phone))).Status);

    [Fact]
    public async Task Refresh_ExpiredToken_IsUnauthorized()
    {
        var auth = (await RegisterAsync()).Data!;
        await _app.WithDbAsync(async db =>
        {
            await db.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAtUtc, DateTime.UtcNow.AddMinutes(-1)));
            return 0;
        });

        Assert.Equal(OperationStatus.Unauthorized, (await UseAuthAsync(s => s.RefreshAsync(auth.RefreshToken, Phone))).Status);
    }

    // ---------------------------------------------------------------- Logout

    [Fact]
    public async Task Logout_StopsOnlyThatDevice()
    {
        await RegisterAsync();
        var phone = (await LoginAsync()).Data!;
        var laptop = (await LoginAsync()).Data!;

        Assert.True((await UseAuthAsync(s => s.LogoutAsync(phone.RefreshToken))).Success);

        Assert.False((await UseAuthAsync(s => s.RefreshAsync(phone.RefreshToken, Phone))).Success);
        Assert.True((await UseAuthAsync(s => s.RefreshAsync(laptop.RefreshToken, Phone))).Success);
    }

    [Fact]
    public async Task ASignedOutToken_ShownAgain_IsJustRefused_ItDoesNotCloseTheOtherSessions()
    {
        await RegisterAsync();
        var phone = (await LoginAsync()).Data!;
        var laptop = (await LoginAsync()).Data!;
        await UseAuthAsync(s => s.LogoutAsync(phone.RefreshToken));

        // The phone's app retries with its dead token several times: the laptop must not be touched.
        for (var i = 0; i < 3; i++)
            Assert.Equal(OperationStatus.Unauthorized, (await UseAuthAsync(s => s.RefreshAsync(phone.RefreshToken, Phone))).Status);

        Assert.True((await UseAuthAsync(s => s.RefreshAsync(laptop.RefreshToken, Phone))).Success);
    }

    [Fact]
    public async Task ATokenClosedBySignOutEverywhere_CannotSignOutTheNewSession()
    {
        var registered = (await RegisterAsync()).Data!;
        var oldLaptop = (await LoginAsync()).Data!;
        await UseAuthAsync(s => s.LogoutAllAsync(registered.User.Id));
        var newPhone = (await LoginAsync()).Data!;   // the user signs in again after "sign out everywhere"

        // The old laptop still holds its dead token and tries to refresh.
        Assert.Equal(OperationStatus.Unauthorized, (await UseAuthAsync(s => s.RefreshAsync(oldLaptop.RefreshToken, Phone))).Status);

        Assert.True((await UseAuthAsync(s => s.RefreshAsync(newPhone.RefreshToken, Phone))).Success);
    }

    [Fact]
    public async Task Logout_WithAnUnknownToken_IsStillASuccess()
        => Assert.True((await UseAuthAsync(s => s.LogoutAsync("whatever"))).Success);

    [Fact]
    public async Task LogoutAll_StopsEveryDevice_AndChangesTheSecurityStamp()
    {
        var registered = (await RegisterAsync()).Data!;
        var laptop = (await LoginAsync()).Data!;
        var stampBefore = await _app.WithDbAsync(db => Task.FromResult(db.Users.Single().SecurityStamp));

        Assert.True((await UseAuthAsync(s => s.LogoutAllAsync(registered.User.Id))).Success);

        Assert.False((await UseAuthAsync(s => s.RefreshAsync(laptop.RefreshToken, Phone))).Success);
        var stampAfter = await _app.WithDbAsync(db => Task.FromResult(db.Users.Single().SecurityStamp));
        Assert.NotEqual(stampBefore, stampAfter);   // this is what kills the access tokens that are still "alive"
    }

    [Fact]
    public async Task LogoutAll_UnknownUser_IsNotFound()
        => Assert.Equal(OperationStatus.NotFound, (await UseAuthAsync(s => s.LogoutAllAsync(999))).Status);

    // ---------------------------------------------------------------- Change password

    [Fact]
    public async Task ChangePassword_WorksWithTheNewPasswordOnly_AndClosesTheOtherDevices()
    {
        var registered = (await RegisterAsync()).Data!;
        var otherDevice = (await LoginAsync()).Data!;

        var changed = await UseAuthAsync(s => s.ChangePasswordAsync(
            registered.User.Id, new ChangeMyPasswordDto { CurrentPassword = Password, NewPassword = "NewPassw0rd2" }, Phone));

        Assert.True(changed.Success);
        Assert.False((await LoginAsync(password: Password)).Success);
        Assert.True((await LoginAsync(password: "NewPassw0rd2")).Success);
        Assert.False((await UseAuthAsync(s => s.RefreshAsync(otherDevice.RefreshToken, Phone))).Success);
        Assert.True(changed.Data!.AccessToken.Length > 0);   // this device gets a fresh pair
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_IsRefused_AndTheOldPasswordStillWorks()
    {
        var registered = (await RegisterAsync()).Data!;

        var result = await UseAuthAsync(s => s.ChangePasswordAsync(
            registered.User.Id, new ChangeMyPasswordDto { CurrentPassword = "Wrong1234", NewPassword = "NewPassw0rd2" }, Phone));

        Assert.False(result.Success);
        Assert.True((await LoginAsync()).Success);
    }
}

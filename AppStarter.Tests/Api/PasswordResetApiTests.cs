using System.Net;
using System.Text.RegularExpressions;

namespace AppStarter.Tests.Api;

/// <summary>Forgot password, in 3 steps: send a code, check the code, choose a new password.</summary>
[Collection(ApiCollection.Name)]
public class PasswordResetApiTests(ApiFactory factory)
{
    // The e-mail contains the code like this: <b>123456</b>. The fake sender kept the e-mail, so the test can read it.
    private string LastCodeSentTo(string email)
    {
        var mail = Assert.Single(factory.Emails.To(email));
        var match = Regex.Match(mail.Body, @"<b>(\d{6})</b>");
        Assert.True(match.Success, "The e-mail has no 6-digit code.");
        return match.Groups[1].Value;
    }

    [Fact]
    public async Task TheWholeStory_ForgotVerifyReset_ThenTheNewPasswordWorks()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();
        var phone = factory.NewClient();

        // Step 1: ask for a code.
        var forgot = await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/forgot-password", new { identifier = email });
        Assert.Equal(HttpStatusCode.OK, forgot.Status);
        var code = LastCodeSentTo(email);

        // Step 2: send the code back, get a short-lived reset token.
        var verify = await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/verify-code", new { identifier = email, code });
        Assert.Equal(HttpStatusCode.OK, verify.Status);
        var resetToken = verify.Data.GetProperty("resetToken").GetString();

        // Step 3: choose the new password.
        var reset = await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/reset-password",
            new { identifier = email, resetToken, newPassword = "BrandNewPassw0rd" });
        Assert.Equal(HttpStatusCode.OK, reset.Status);

        var oldLogin = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password = ApiFactory.Password });
        var newLogin = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password = "BrandNewPassw0rd" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.Status);
        Assert.Equal(HttpStatusCode.OK, newLogin.Status);
    }

    [Fact]
    public async Task ForgotPassword_ForAnUnknownEmail_GivesTheSameAnswer_AndSendsNothing()
    {
        var unknown = $"nobody-{Guid.NewGuid():N}@example.com";

        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/forgot-password", new { identifier = unknown });

        // Same 200 as for a real account: the caller must not learn which e-mails are registered.
        Assert.Equal(HttpStatusCode.OK, reply.Status);
        Assert.Empty(factory.Emails.To(unknown));
    }

    [Fact]
    public async Task VerifyCode_WithAWrongCode_Is400()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();
        var phone = factory.NewClient();
        await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/forgot-password", new { identifier = email });
        var realCode = LastCodeSentTo(email);
        var wrong = realCode == "000000" ? "111111" : "000000";

        var reply = await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/verify-code", new { identifier = email, code = wrong });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task ResetPassword_WithAMadeUpToken_Is400_AndThePasswordIsNotChanged()
    {
        var (_, _, email) = await factory.RegisteredUserAsync();

        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/reset-password",
            new { identifier = email, resetToken = "made-up-token", newPassword = "BrandNewPassw0rd" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        var login = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", new { userName = email, password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, login.Status);
    }

    [Fact]
    public async Task ResetToken_CannotBeUsedForAnotherAccount()
    {
        var (_, _, victim) = await factory.RegisteredUserAsync();
        var (_, _, attacker) = await factory.RegisteredUserAsync();
        var phone = factory.NewClient();

        await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/forgot-password", new { identifier = attacker });
        var code = LastCodeSentTo(attacker);
        var token = (await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/verify-code", new { identifier = attacker, code }))
            .Data.GetProperty("resetToken").GetString();

        // The attacker's own token, used on the victim's account.
        var reply = await phone.SendJsonAsync(HttpMethod.Post, "/api/auth/reset-password",
            new { identifier = victim, resetToken = token, newPassword = "HackedPassw0rd" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }
}

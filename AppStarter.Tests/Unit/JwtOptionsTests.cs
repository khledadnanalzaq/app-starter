using AppStarter.Infrastructure.Auth;

namespace AppStarter.Tests.Unit;

/// <summary>"Fail fast": a missing or weak secret must stop the application at start-up, not on the first sign in.</summary>
public class JwtOptionsTests
{
    private static JwtOptions Valid() => new()
    {
        Issuer = "issuer",
        Audience = "audience",
        SecretKey = new string('k', 32),
    };

    [Fact]
    public void ValidSettings_DoNotThrow() => Valid().Validate();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("too-short")]
    public void MissingOrShortSecret_Throws(string secret)
    {
        var options = Valid();
        options.SecretKey = secret;

        var ex = Assert.Throws<InvalidOperationException>(options.Validate);
        Assert.Contains("Jwt:SecretKey", ex.Message);
    }

    [Fact]
    public void MissingIssuer_Throws()
    {
        var options = Valid();
        options.Issuer = "";

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void MissingAudience_Throws()
    {
        var options = Valid();
        options.Audience = "";

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void RefreshTokenHash_IsStable_AndDifferentForDifferentTokens()
    {
        Assert.Equal(JwtTokenFactory.Hash("abc"), JwtTokenFactory.Hash("abc"));
        Assert.NotEqual(JwtTokenFactory.Hash("abc"), JwtTokenFactory.Hash("abd"));
        Assert.DoesNotContain("abc", JwtTokenFactory.Hash("abc"));
    }
}

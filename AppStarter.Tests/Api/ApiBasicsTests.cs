using System.Net;
using System.Net.Http.Headers;

namespace AppStarter.Tests.Api;

/// <summary>The things every endpoint shares: health, the shape of errors, tokens, languages, rate limiting.</summary>
[Collection(ApiCollection.Name)]
public class ApiBasicsTests(ApiFactory factory)
{
    [Fact]
    public async Task Health_AnswersHealthy_WhenTheDatabaseIsReachable()
    {
        var response = await factory.NewClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutAToken_Is401_InTheNormalShape()
    {
        var reply = await factory.NewClient().GetApiAsync("/api/account/me");

        Assert.Equal(HttpStatusCode.Unauthorized, reply.Status);
        Assert.False(reply.Success);                 // { "success": false, "message": "...", "errors": [...] }
        Assert.False(string.IsNullOrWhiteSpace(reply.Message));
    }

    [Fact]
    public async Task ProtectedEndpoint_WithAGarbageToken_Is401()
    {
        var client = factory.NewClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "this.is.not-a-token");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync("/api/account/me")).Status);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithATokenThatWasChanged_Is401()
    {
        var (client, auth) = await factory.SignedInAdminAsync();
        var token = auth.GetProperty("accessToken").GetString()!;
        var tampered = token[..^3] + (token.EndsWith("AAA") ? "BBB" : "AAA");   // the signature no longer matches
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetApiAsync("/api/account/me")).Status);
    }

    [Fact]
    public async Task UnknownRoute_Is404()
        => Assert.Equal(HttpStatusCode.NotFound, (await factory.NewClient().GetAsync("/api/nothing-here")).StatusCode);

    [Fact]
    public async Task ErrorMessages_FollowTheAcceptLanguageHeader()
    {
        var english = factory.NewClient();
        english.DefaultRequestHeaders.Add("Accept-Language", "en");
        var arabic = factory.NewClient();
        arabic.DefaultRequestHeaders.Add("Accept-Language", "ar");
        var body = new { userName = "nobody@example.com", password = "whatever1" };

        var en = await english.SendJsonAsync(HttpMethod.Post, "/api/auth/login", body);
        var ar = await arabic.SendJsonAsync(HttpMethod.Post, "/api/auth/login", body);

        Assert.Equal(HttpStatusCode.Unauthorized, en.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, ar.Status);
        Assert.NotEqual(en.Message, ar.Message);
        Assert.Matches("[؀-ۿ]", ar.Message!);   // the Arabic answer contains Arabic letters
    }

    [Fact]
    public async Task SignInEndpoints_AreRateLimited_AfterTenCallsInAMinute()
    {
        var client = factory.NewClient();   // one phone = one IP address
        var body = new { userName = "nobody@example.com", password = "whatever1" };

        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", body)).Status);

        var eleventh = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", body);

        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.Status);
        Assert.False(eleventh.Success);

        // Another phone (another IP) is not affected.
        var other = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/auth/login", body);
        Assert.Equal(HttpStatusCode.Unauthorized, other.Status);
    }
}

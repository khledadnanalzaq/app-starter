using System.Net;

namespace AppStarter.Tests.Api;

/// <summary>The REST example: verbs, status codes and permissions of /api/banners.</summary>
[Collection(ApiCollection.Name)]
public class BannersApiTests(ApiFactory factory)
{
    private static string Title() => "Banner " + Guid.NewGuid().ToString("N")[..8];

    private async Task<(HttpClient Admin, int Id, string Title)> CreateBannerAsync(bool isActive = true)
    {
        var (admin, _) = await factory.SignedInAdminAsync();
        var image = await ApiFactory.UploadPngAsync(admin);
        var title = Title();

        var reply = await admin.SendJsonAsync(HttpMethod.Post, "/api/banners", new { title, imagePath = image, isActive });
        Assert.Equal(HttpStatusCode.Created, reply.Status);
        return (admin, reply.Data.GetProperty("id").GetInt32(), title);
    }

    // ---------------------------------------------------------------- read (public)

    [Fact]
    public async Task List_IsPublic_AndShowsOnlyActiveBanners()
    {
        var active = Title();
        var inactive = Title();
        await factory.SeedBannerAsync(active, isActive: true);
        await factory.SeedBannerAsync(inactive, isActive: false);

        var reply = await factory.NewClient().GetApiAsync("/api/banners?pageSize=50");

        Assert.Equal(HttpStatusCode.OK, reply.Status);
        var titles = reply.Data.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString()).ToList();
        Assert.Contains(active, titles);
        Assert.DoesNotContain(inactive, titles);
    }

    [Fact]
    public async Task List_SearchAndPaging_Work()
    {
        var unique = Guid.NewGuid().ToString("N")[..10];
        for (var i = 1; i <= 3; i++)
            await factory.SeedBannerAsync($"{unique} number {i}");

        var reply = await factory.NewClient().GetApiAsync($"/api/banners?search={unique}&page=2&pageSize=2&sort=title&dir=asc");

        Assert.Equal(3, reply.Data.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, reply.Data.GetProperty("totalPages").GetInt32());
        var only = Assert.Single(reply.Data.GetProperty("items").EnumerateArray());   // page 2 has the third banner
        Assert.Equal($"{unique} number 3", only.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("?sort=password")]            // not a sortable column
    [InlineData("?sort=title;drop table")]
    [InlineData("?dir=sideways")]
    [InlineData("?pageSize=500")]             // more than the maximum (50)
    [InlineData("?page=0")]
    public async Task List_BadQuery_Is400(string query)
    {
        var reply = await factory.NewClient().GetApiAsync("/api/banners" + query);

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        Assert.False(reply.Success);
    }

    [Fact]
    public async Task List_IncludeInactive_NeedsTheViewPermission()
    {
        var (visitor, _, _) = (factory.NewClient(), 0, 0);
        var (user, _, _) = await factory.RegisteredUserAsync();
        var (admin, _) = await factory.SignedInAdminAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetApiAsync("/api/banners?includeInactive=true")).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetApiAsync("/api/banners?includeInactive=true")).Status);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetApiAsync("/api/banners?includeInactive=true")).Status);
    }

    [Fact]
    public async Task GetOne_UnknownId_Is404()
        => Assert.Equal(HttpStatusCode.NotFound, (await factory.NewClient().GetApiAsync("/api/banners/99999")).Status);

    [Fact]
    public async Task GetOne_InactiveBanner_Is404ForVisitors_AndOkForStaff()
    {
        var (admin, id, _) = await CreateBannerAsync(isActive: false);

        // 404, not 403: we don't even confirm that it exists.
        Assert.Equal(HttpStatusCode.NotFound, (await factory.NewClient().GetApiAsync($"/api/banners/{id}")).Status);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetApiAsync($"/api/banners/{id}")).Status);
    }

    [Fact]
    public async Task GetOne_ReturnsTheFullPictureUrl()
    {
        var (_, id, _) = await CreateBannerAsync();

        var reply = await factory.NewClient().GetApiAsync($"/api/banners/{id}");

        var path = reply.Data.GetProperty("imagePath").GetString()!;
        Assert.StartsWith("/uploads/banners/", path);
        Assert.Equal("http://localhost" + path, reply.Data.GetProperty("imageUrl").GetString());
    }

    // ---------------------------------------------------------------- create

    [Fact]
    public async Task Create_Is201_WithALocationHeaderPointingAtTheNewBanner()
    {
        var (admin, _) = await factory.SignedInAdminAsync();
        var image = await ApiFactory.UploadPngAsync(admin);

        var reply = await admin.SendJsonAsync(HttpMethod.Post, "/api/banners",
            new { title = "  Trimmed title  ", description = "d", imagePath = image, link = "https://example.com", isActive = true });

        Assert.Equal(HttpStatusCode.Created, reply.Status);
        Assert.Equal("Trimmed title", reply.Data.GetProperty("title").GetString());
        var location = reply.Raw.Headers.Location!;
        Assert.EndsWith("/api/banners/" + reply.Data.GetProperty("id").GetInt32(), location.ToString());
        Assert.Equal(HttpStatusCode.OK, (await factory.NewClient().GetApiAsync(location.PathAndQuery)).Status);
    }

    [Fact]
    public async Task Create_WithoutSigningIn_Is401()
    {
        var reply = await factory.NewClient().SendJsonAsync(HttpMethod.Post, "/api/banners",
            new { title = Title(), imagePath = "/uploads/banners/a.png" });

        Assert.Equal(HttpStatusCode.Unauthorized, reply.Status);
    }

    [Fact]
    public async Task Create_SignedInButWithoutThePermission_Is403()
    {
        var (user, _, _) = await factory.RegisteredUserAsync();

        var reply = await user.SendJsonAsync(HttpMethod.Post, "/api/banners",
            new { title = Title(), imagePath = "/uploads/banners/a.png" });

        Assert.Equal(HttpStatusCode.Forbidden, reply.Status);
        Assert.False(reply.Success);
    }

    [Fact]
    public async Task Create_MissingTitle_Is400()
    {
        var (admin, _) = await factory.SignedInAdminAsync();

        var reply = await admin.SendJsonAsync(HttpMethod.Post, "/api/banners", new { title = "", imagePath = "/uploads/banners/a.png" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
        Assert.NotEmpty(reply.Body.GetProperty("errors").EnumerateArray());
    }

    [Theory]
    [InlineData("/uploads/banners/../../appsettings.json")]
    [InlineData("https://evil.example.com/a.png")]
    [InlineData("/uploads/user_profile_photos/a.png")]
    public async Task Create_WithAPicturePathThatIsNotInTheBannersFolder_Is400(string imagePath)
    {
        var (admin, _) = await factory.SignedInAdminAsync();

        var reply = await admin.SendJsonAsync(HttpMethod.Post, "/api/banners", new { title = Title(), imagePath });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task Create_WithABadLink_Is400()
    {
        var (admin, _) = await factory.SignedInAdminAsync();

        var reply = await admin.SendJsonAsync(HttpMethod.Post, "/api/banners",
            new { title = Title(), imagePath = "/uploads/banners/a.png", link = "not a url" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    // ---------------------------------------------------------------- update / patch / delete

    [Fact]
    public async Task Put_ReplacesTheFields()
    {
        var (admin, id, _) = await CreateBannerAsync();
        var current = (await admin.GetApiAsync($"/api/banners/{id}")).Data.GetProperty("imagePath").GetString();

        // PUT = "replace the whole thing": the full body is sent, picture path included.
        var reply = await admin.SendJsonAsync(HttpMethod.Put, $"/api/banners/{id}",
            new { title = "Renamed", description = "New text", imagePath = current, isActive = true });

        Assert.Equal(HttpStatusCode.OK, reply.Status);
        Assert.Equal("Renamed", reply.Data.GetProperty("title").GetString());
        Assert.Equal("New text", reply.Data.GetProperty("description").GetString());
        Assert.Equal(current, reply.Data.GetProperty("imagePath").GetString());
    }

    [Fact]
    public async Task Put_WithANewPicture_ReplacesIt_AndTheOldFileIsDeleted()
    {
        var (admin, id, _) = await CreateBannerAsync();
        var oldPath = (await admin.GetApiAsync($"/api/banners/{id}")).Data.GetProperty("imagePath").GetString()!;
        var newPath = await ApiFactory.UploadPngAsync(admin);

        var reply = await admin.SendJsonAsync(HttpMethod.Put, $"/api/banners/{id}", new { title = "Same", imagePath = newPath, isActive = true });

        Assert.Equal(newPath, reply.Data.GetProperty("imagePath").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await factory.NewClient().GetAsync(oldPath)).StatusCode);   // the old file is gone from disk
        Assert.Equal(HttpStatusCode.OK, (await factory.NewClient().GetAsync(newPath)).StatusCode);
    }

    [Fact]
    public async Task Put_WithoutThePicturePath_Is400()
    {
        var (admin, id, _) = await CreateBannerAsync();

        var reply = await admin.SendJsonAsync(HttpMethod.Put, $"/api/banners/{id}", new { title = "No picture" });

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task Put_UnknownBanner_Is404()
    {
        var (admin, _) = await factory.SignedInAdminAsync();

        var reply = await admin.SendJsonAsync(HttpMethod.Put, "/api/banners/99999", new { title = Title(), imagePath = "/uploads/banners/a.png" });

        Assert.Equal(HttpStatusCode.NotFound, reply.Status);
    }

    [Fact]
    public async Task Put_WithoutThePermission_Is403()
    {
        var (_, id, _) = await CreateBannerAsync();
        var (user, _, _) = await factory.RegisteredUserAsync();

        var reply = await user.SendJsonAsync(HttpMethod.Put, $"/api/banners/{id}", new { title = "Hacked", imagePath = "/uploads/banners/a.png" });

        Assert.Equal(HttpStatusCode.Forbidden, reply.Status);
    }

    [Fact]
    public async Task Patch_Status_SwitchesTheBannerOffAndOn()
    {
        var (admin, id, _) = await CreateBannerAsync(isActive: true);

        var off = await admin.SendJsonAsync(HttpMethod.Patch, $"/api/banners/{id}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, off.Status);
        Assert.False(off.Data.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await factory.NewClient().GetApiAsync($"/api/banners/{id}")).Status);   // hidden from visitors

        var on = await admin.SendJsonAsync(HttpMethod.Patch, $"/api/banners/{id}/status", new { isActive = true });
        Assert.True(on.Data.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await factory.NewClient().GetApiAsync($"/api/banners/{id}")).Status);
    }

    [Fact]
    public async Task Patch_Status_ToTheValueItAlreadyHas_ChangesNothingAndIsStill200()
    {
        var (admin, id, _) = await CreateBannerAsync(isActive: true);

        var reply = await admin.SendJsonAsync(HttpMethod.Patch, $"/api/banners/{id}/status", new { isActive = true });

        Assert.Equal(HttpStatusCode.OK, reply.Status);
        Assert.True(reply.Data.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Delete_Is204_ThenTheBannerIsGone_AndDeletingAgainIs404()
    {
        var (admin, id, _) = await CreateBannerAsync();

        var deleted = await admin.SendJsonAsync(HttpMethod.Delete, $"/api/banners/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetApiAsync($"/api/banners/{id}")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.SendJsonAsync(HttpMethod.Delete, $"/api/banners/{id}")).Status);
    }

    [Fact]
    public async Task Delete_WithoutThePermission_Is403_AndTheBannerStays()
    {
        var (admin, id, _) = await CreateBannerAsync();
        var (user, _, _) = await factory.RegisteredUserAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await user.SendJsonAsync(HttpMethod.Delete, $"/api/banners/{id}")).Status);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetApiAsync($"/api/banners/{id}")).Status);
    }

    // ---------------------------------------------------------------- picture upload

    [Fact]
    public async Task Upload_RealPicture_IsSaved_AndServedFromUploads()
    {
        var (admin, _) = await factory.SignedInAdminAsync();

        var path = await ApiFactory.UploadPngAsync(admin);

        Assert.Matches(@"^/uploads/banners/[0-9a-f]{32}\.png$", path);   // a random name, never the name the user sent
        var served = await factory.NewClient().GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal(ApiFactory.TinyPng, await served.Content.ReadAsByteArrayAsync());
        Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Theory]
    [InlineData("virus.jpg")]   // a program renamed to .jpg
    [InlineData("page.html")]
    [InlineData("noextension")]
    public async Task Upload_ThatIsNotARealImage_Is400(string fileName)
    {
        var (admin, _) = await factory.SignedInAdminAsync();
        byte[] program = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00];

        var reply = await admin.SendFileAsync(HttpMethod.Post, "/api/banners/image", fileName, program);

        Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
    }

    [Fact]
    public async Task Upload_WithoutSigningIn_Is401()
    {
        var reply = await factory.NewClient().SendFileAsync(HttpMethod.Post, "/api/banners/image", "a.png", ApiFactory.TinyPng);

        Assert.Equal(HttpStatusCode.Unauthorized, reply.Status);
    }

    [Fact]
    public async Task Upload_SignedInButWithoutThePermission_Is403()
    {
        var (user, _, _) = await factory.RegisteredUserAsync();

        var reply = await user.SendFileAsync(HttpMethod.Post, "/api/banners/image", "a.png", ApiFactory.TinyPng);

        Assert.Equal(HttpStatusCode.Forbidden, reply.Status);
    }

    [Fact]
    public async Task Uploads_DoNotServeAFileOutsideTheUploadsFolder()
    {
        var client = factory.NewClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/uploads/../appsettings.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/uploads/banners/")).StatusCode);   // no folder listing
    }
}

using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Banners;
using AppStarter.Domain.Models;
using AppStarter.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Tests.Services;

/// <summary>
/// Service test: the real BannersService + a real database in memory. No web server, no browser.
/// Each test starts with an empty database (xUnit creates a new instance of the class for every test).
/// </summary>
public class BannersServiceTests : IDisposable
{
    private const string Image = "/uploads/banners/abc123.png";

    private readonly TestServices _app = new();

    public void Dispose() => _app.Dispose();

    private static CreateEditBannerDto NewBanner(string title = "Summer sale", string image = Image, bool active = true) => new()
    {
        Title = title,
        BannerImage = image,
        IsActive = active,
    };

    private async Task<int> CreateAsync(string title = "Summer sale", bool active = true)
    {
        using var scope = _app.NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().CreateAsync(NewBanner(title, Image, active));
        Assert.True(result.Success);
        return result.ReturnId;
    }

    private async Task<PagedResultDto<List<BannerDto>>> ListAsync(
        string? keyword = null, bool? isActive = null, string? sort = null, string? dir = "asc", int skip = 0, int pageSize = 50)
    {
        using var scope = _app.NewScope();
        return await scope.ServiceProvider.GetRequiredService<IBannersService>().GetAllAsync(new PagedResultRequestDto<BannerDto>
        {
            SearchValue = new BannerDto { Keyword = keyword, IsActive = isActive },
            SortColumn = sort!,
            SortColumnDirection = dir!,
            Skip = skip,
            PageSize = pageSize,
        });
    }

    // ---------------------------------------------------------------- Create

    [Fact]
    public async Task Create_ValidBanner_IsSavedAndReturnsItsId()
    {
        var id = await CreateAsync("Summer sale");

        var saved = await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)));
        Assert.Equal("Summer sale", saved.Title);
        Assert.Equal(Image, saved.BannerImage);
        Assert.True(saved.IsActive);
    }

    [Theory]
    [InlineData("/uploads/banners/../secret.png")]       // climbs out of the folder
    [InlineData("/uploads/user_profile_photos/a.png")]   // somebody else's folder
    [InlineData("https://evil.com/a.png")]               // another website
    [InlineData("")]                                     // a banner must have an image
    public async Task Create_ImagePathThatIsNotAFileInTheBannersFolder_IsRefused(string image)
    {
        using var scope = _app.NewScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().CreateAsync(NewBanner(image: image));

        Assert.False(result.Success);
        Assert.Equal(OperationStatus.Failed, result.Status);
        Assert.Empty(await _app.WithDbAsync(db => Task.FromResult(db.Banners.ToList())));
    }

    // ---------------------------------------------------------------- Read / list

    [Fact]
    public async Task GetById_UnknownId_ReturnsAnEmptyDto()
    {
        using var scope = _app.NewScope();

        var banner = await scope.ServiceProvider.GetRequiredService<IBannersService>().GetByIdOrDefaultAsync(999);

        Assert.Equal(0, banner.Id);
    }

    [Fact]
    public async Task List_SearchByTitle_IsNotCaseSensitive()
    {
        await CreateAsync("Summer Sale");
        await CreateAsync("Winter offer");

        var page = await ListAsync(keyword: "SALE");

        var only = Assert.Single(page.Data);
        Assert.Equal("Summer Sale", only.Title);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_FilterByActive_ReturnsOnlyThatKind()
    {
        await CreateAsync("On", active: true);
        await CreateAsync("Off", active: false);

        Assert.Equal(["On"], (await ListAsync(isActive: true)).Data.Select(b => b.Title));
        Assert.Equal(["Off"], (await ListAsync(isActive: false)).Data.Select(b => b.Title));
        Assert.Equal(2, (await ListAsync(isActive: null)).TotalCount);
    }

    [Fact]
    public async Task List_Paging_ReturnsTheRequestedPage_AndTheTotalOfAllPages()
    {
        foreach (var title in new[] { "A", "B", "C", "D", "E" })
            await CreateAsync(title);

        var secondPage = await ListAsync(sort: "title", dir: "asc", skip: 2, pageSize: 2);

        Assert.Equal(["C", "D"], secondPage.Data.Select(b => b.Title));
        Assert.Equal(5, secondPage.TotalCount);
    }

    [Theory]
    [InlineData("asc", new[] { "A", "B", "C" })]
    [InlineData("desc", new[] { "C", "B", "A" })]
    public async Task List_Sort_FollowsTheDirection(string dir, string[] expected)
    {
        foreach (var title in new[] { "B", "C", "A" })
            await CreateAsync(title);

        var page = await ListAsync(sort: "Title", dir: dir);

        Assert.Equal(expected, page.Data.Select(b => b.Title));
    }

    [Theory]
    [InlineData("Title; DROP TABLE Banners")]
    [InlineData("Id) OR 1==1 //")]
    [InlineData("NotAColumn")]
    public async Task List_SortColumnFromTheClientThatIsNotInTheAllowedList_IsIgnored_NotExecuted(string evilSort)
    {
        await CreateAsync("A");
        await CreateAsync("B");

        var page = await ListAsync(sort: evilSort);   // must not throw, must not run the text

        Assert.Equal(2, page.TotalCount);
    }

    // ---------------------------------------------------------------- Update

    [Fact]
    public async Task Update_ChangesTheFields()
    {
        var id = await CreateAsync("Old title");
        var dto = NewBanner("New title");
        dto.Id = id;
        dto.Description = "Now with a description";

        using var scope = _app.NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().UpdateAsync(dto);

        Assert.True(result.Success);
        var saved = await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)));
        Assert.Equal("New title", saved.Title);
        Assert.Equal("Now with a description", saved.Description);
    }

    [Fact]
    public async Task Update_WithoutANewImage_KeepsTheOldImage()
    {
        var id = await CreateAsync();
        var dto = NewBanner("Renamed", image: "");
        dto.Id = id;

        using var scope = _app.NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().UpdateAsync(dto);

        Assert.True(result.Success);
        var saved = await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)));
        Assert.Equal(Image, saved.BannerImage);
        Assert.Empty(_app.Files.Deleted);   // nothing was replaced, so no file was deleted
    }

    [Fact]
    public async Task Update_WithANewImage_DeletesTheReplacedFile()
    {
        var id = await CreateAsync();
        var dto = NewBanner("Same", image: "/uploads/banners/new-picture.png");
        dto.Id = id;

        using var scope = _app.NewScope();
        await scope.ServiceProvider.GetRequiredService<IBannersService>().UpdateAsync(dto);

        Assert.Equal([Image], _app.Files.Deleted);
    }

    [Fact]
    public async Task Update_UnknownId_IsNotFound()
    {
        var dto = NewBanner();
        dto.Id = 999;

        using var scope = _app.NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().UpdateAsync(dto);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Update_WithAnImagePathOutsideTheFolder_IsRefused_AndNothingChanges()
    {
        var id = await CreateAsync("Original");
        var dto = NewBanner("Hacked", image: "/uploads/banners/../../appsettings.json");
        dto.Id = id;

        using var scope = _app.NewScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().UpdateAsync(dto);

        Assert.False(result.Success);
        var saved = await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)));
        Assert.Equal("Original", saved.Title);
    }

    // ---------------------------------------------------------------- Activate / delete

    [Fact]
    public async Task ToggleActivation_FlipsTheFlagBothWays()
    {
        var id = await CreateAsync(active: true);

        using (var scope = _app.NewScope())
            await scope.ServiceProvider.GetRequiredService<IBannersService>().ToggleActivationAsync(id);
        Assert.False((await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)))).IsActive);

        using (var scope = _app.NewScope())
            await scope.ServiceProvider.GetRequiredService<IBannersService>().ToggleActivationAsync(id);
        Assert.True((await _app.WithDbAsync(db => Task.FromResult(db.Banners.Single(b => b.Id == id)))).IsActive);
    }

    [Fact]
    public async Task ToggleActivation_UnknownId_IsNotFound()
    {
        using var scope = _app.NewScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().ToggleActivationAsync(999);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Delete_IsSoft_TheRowStaysButDisappearsFromEveryQuery_AndTheImageFileIsDeleted()
    {
        var id = await CreateAsync();

        using (var scope = _app.NewScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().DeleteAsync(id);
            Assert.True(result.Success);
        }

        // The query filter hides it...
        Assert.Equal(0, (await ListAsync()).TotalCount);
        // ...but the row is still in the table (IgnoreQueryFilters shows deleted rows too).
        var row = await _app.WithDbAsync(db => Task.FromResult(db.Banners.IgnoreQueryFilters().Single(b => b.Id == id)));
        Assert.True(row.IsDeleted);
        Assert.False(row.IsActive);
        Assert.Null(row.BannerImage);
        Assert.Equal([Image], _app.Files.Deleted);
    }

    [Fact]
    public async Task Delete_UnknownId_IsNotFound()
    {
        using var scope = _app.NewScope();

        var result = await scope.ServiceProvider.GetRequiredService<IBannersService>().DeleteAsync(999);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Delete_TwiceInARow_SecondTimeIsNotFound()
    {
        var id = await CreateAsync();
        using (var scope = _app.NewScope())
            await scope.ServiceProvider.GetRequiredService<IBannersService>().DeleteAsync(id);

        using var second = _app.NewScope();
        var result = await second.ServiceProvider.GetRequiredService<IBannersService>().DeleteAsync(id);

        Assert.Equal(OperationStatus.NotFound, result.Status);
    }
}

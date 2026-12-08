using AppStarter.Domain.Constants;

namespace AppStarter.Tests.Unit;

/// <summary>A path that comes back from the browser is never trusted. These tests are the "attacker's list".</summary>
public class UploadPathsTests
{
    [Theory]
    [InlineData("/uploads/banners/9eb1c2.png")]
    [InlineData("/uploads/banners/a_b-c.JPG")]
    [InlineData("/UPLOADS/BANNERS/a.png")]                  // the prefix is not case sensitive
    public void IsInFolder_RealFile_ReturnsTrue(string path)
        => Assert.True(UploadPaths.IsInFolder(path, UploadPaths.BannersFolder));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/uploads/banners/")]                        // no file name
    [InlineData("/uploads/banners/../secret.txt")]           // climbs out of the folder
    [InlineData("/uploads/banners/..\\secret.txt")]
    [InlineData("/uploads/banners/sub/a.png")]               // extra sub folder
    [InlineData("/uploads/user_profile_photos/a.png")]       // another folder
    [InlineData("/uploads/banners/a.png\n")]                 // trailing new line
    [InlineData("/uploads/banners/a b.png")]                 // space
    [InlineData("https://evil.com/uploads/banners/a.png")]   // another site
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("/etc/passwd")]
    public void IsInFolder_AnythingElse_ReturnsFalse(string? path)
        => Assert.False(UploadPaths.IsInFolder(path, UploadPaths.BannersFolder));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/uploads/banners/a.png")]
    public void IsEmptyOrInFolder_EmptyOrReal_ReturnsTrue(string? path)
        => Assert.True(UploadPaths.IsEmptyOrInFolder(path, UploadPaths.BannersFolder));

    [Fact]
    public void IsEmptyOrInFolder_BadPath_ReturnsFalse()
        => Assert.False(UploadPaths.IsEmptyOrInFolder("/uploads/banners/../x.png", UploadPaths.BannersFolder));
}

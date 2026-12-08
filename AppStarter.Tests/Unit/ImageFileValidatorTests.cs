using AppStarter.Application.Common;

namespace AppStarter.Tests.Unit;

public class ImageFileValidatorTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] Gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0, 0, 0, 0, 0, 0];
    private static readonly byte[] Webp = [0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50];
    private static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0x00, 0, 0, 0, 0, 0, 0, 0, 0];   // "MZ": a Windows program

    private static string? Validate(string fileName, byte[] bytes)
        => ImageFileValidator.Validate(fileName, bytes.Length, new MemoryStream(bytes));

    [Theory]
    [InlineData("photo.png")]
    [InlineData("PHOTO.PNG")]            // the extension is not case sensitive
    public void RealPng_IsAccepted(string fileName) => Assert.Null(Validate(fileName, Png));

    [Fact] public void RealJpg_IsAccepted() => Assert.Null(Validate("a.jpg", Jpg));
    [Fact] public void RealJpeg_IsAccepted() => Assert.Null(Validate("a.jpeg", Jpg));
    [Fact] public void RealGif_IsAccepted() => Assert.Null(Validate("a.gif", Gif));
    [Fact] public void RealWebp_IsAccepted() => Assert.Null(Validate("a.webp", Webp));

    [Fact]
    public void ProgramRenamedToJpg_IsRefused()
    {
        // The extension says "image", the first bytes say "program": the bytes win.
        Assert.NotNull(Validate("virus.jpg", Exe));
    }

    [Fact]
    public void PngContentWithJpgName_IsRefused() => Assert.NotNull(Validate("a.jpg", Png));

    [Fact]
    public void RiffFileThatIsNotWebp_IsRefused()
    {
        byte[] wav = [0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x41, 0x56, 0x45]; // RIFF....WAVE
        Assert.NotNull(Validate("a.webp", wav));
    }

    [Theory]
    [InlineData("a.exe")]
    [InlineData("a.svg")]                // SVG can carry scripts: not allowed
    [InlineData("a")]
    public void UnknownExtension_IsRefused(string fileName) => Assert.NotNull(Validate(fileName, Png));

    [Fact]
    public void EmptyFile_IsRefused()
        => Assert.NotNull(ImageFileValidator.Validate("a.png", 0, new MemoryStream()));

    [Fact]
    public void FileLargerThanTheLimit_IsRefused()
        => Assert.NotNull(ImageFileValidator.Validate("a.png", ImageFileValidator.MaxSizeInBytes + 1, new MemoryStream(Png)));

    [Fact]
    public void Validate_RewindsTheStream_SoTheFileCanBeSavedAfterwards()
    {
        var stream = new MemoryStream(Png);

        ImageFileValidator.Validate("a.png", Png.Length, stream);

        Assert.Equal(0, stream.Position);
    }
}

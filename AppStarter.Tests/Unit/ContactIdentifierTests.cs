using AppStarter.Application.Common;

namespace AppStarter.Tests.Unit;

/// <summary>
/// Unit test = one small piece of pure logic, no database, no web server. It runs in milliseconds.
/// Pattern: Arrange (prepare) / Act (call) / Assert (check).
/// </summary>
public class ContactIdentifierTests
{
    [Theory]
    [InlineData("ali@example.com", "ali@example.com")]
    [InlineData("  Ali@Example.COM  ", "ali@example.com")]   // trimmed and lower-cased
    public void Parse_ValidEmail_ReturnsEmail(string input, string expected)
    {
        var (kind, value) = ContactIdentifier.Parse(input);

        Assert.Equal(ContactKind.Email, kind);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("+970 59-123-4567", "+970591234567")]
    [InlineData("00970591234567", "+970591234567")]          // "00" becomes "+"
    [InlineData("(059) 123 4567", "0591234567")]
    public void Parse_Phone_ReturnsNormalizedPhone(string input, string expected)
    {
        var (kind, value) = ContactIdentifier.Parse(input);

        Assert.Equal(ContactKind.Phone, kind);
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email@")]        // has "@" so it must be a valid email
    [InlineData("12345")]                // too short for a phone number
    [InlineData("1234567890123456")]     // 16 digits: too long
    [InlineData("abc12345678")]          // letters are not allowed
    public void Parse_BadInput_ReturnsInvalid(string? input)
    {
        var (kind, _) = ContactIdentifier.Parse(input);

        Assert.Equal(ContactKind.Invalid, kind);
    }

    [Fact]
    public void NormalizePhone_NullOrEmpty_ReturnsNull()
    {
        Assert.Null(ContactIdentifier.NormalizePhone(null));
        Assert.Null(ContactIdentifier.NormalizePhone(""));
    }
}

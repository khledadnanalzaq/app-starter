using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AppStarter.Application.Common
{
    public enum ContactKind
    {
        Invalid = 0,
        Email = 1,
        Phone = 2
    }

    /// <summary>
    /// "ali@example.com" or "+970 59-123-4567": which one is it, and how do we store it?
    /// Pure logic (no database), so it is easy to unit-test.
    /// Rule: it is an EMAIL when it has an "@", otherwise we treat it as a PHONE number.
    /// </summary>
    public static class ContactIdentifier
    {
        private static readonly EmailAddressAttribute EmailValidator = new();
        private static readonly Regex PhoneChars = new(@"[\s\-\.\(\)]", RegexOptions.Compiled);

        public static (ContactKind Kind, string Value) Parse(string? input)
        {
            var text = input?.Trim();
            if (string.IsNullOrEmpty(text))
                return (ContactKind.Invalid, string.Empty);

            if (text.Contains('@'))
                return EmailValidator.IsValid(text)
                    ? (ContactKind.Email, text.ToLowerInvariant())
                    : (ContactKind.Invalid, text);

            var phone = NormalizePhone(text);
            return phone != null ? (ContactKind.Phone, phone) : (ContactKind.Invalid, text);
        }

        /// <summary>
        /// Keeps a leading "+" and the digits: "+970 (59) 123-4567" -> "+970591234567"; "00970591234567" -> "+970591234567".
        /// Returns null when it is not a phone number (8 to 15 digits).
        /// </summary>
        public static string? NormalizePhone(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return null;

            var text = PhoneChars.Replace(input.Trim(), string.Empty);

            if (text.StartsWith("00"))
                text = "+" + text[2..];

            var digits = text.StartsWith('+') ? text[1..] : text;

            if (digits.Length < 8 || digits.Length > 15 || !digits.All(char.IsDigit))
                return null;

            return text;
        }
    }
}

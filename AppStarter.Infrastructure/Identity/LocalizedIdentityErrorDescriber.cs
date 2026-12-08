using AppStarter.Application.Resources;
using Microsoft.AspNetCore.Identity;

namespace AppStarter.Infrastructure.Identity
{
    /// <summary>
    /// Identity's own error messages (weak password, duplicate email...) are English only.
    /// This class gives the most common ones from Global.resx / Global.ar.resx, so they follow the language of the request.
    /// Registered with .AddErrorDescriber&lt;LocalizedIdentityErrorDescriber&gt;() in both Program.cs files.
    /// </summary>
    public class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
    {
        private static IdentityError Make(string code, string description) => new() { Code = code, Description = description };

        public override IdentityError PasswordTooShort(int length)
            => Make(nameof(PasswordTooShort), string.Format(Global.Identity_PasswordTooShort, length));

        public override IdentityError PasswordRequiresDigit()
            => Make(nameof(PasswordRequiresDigit), Global.Identity_PasswordRequiresDigit);

        public override IdentityError PasswordRequiresLower()
            => Make(nameof(PasswordRequiresLower), Global.Identity_PasswordRequiresLower);

        public override IdentityError PasswordRequiresUpper()
            => Make(nameof(PasswordRequiresUpper), Global.Identity_PasswordRequiresUpper);

        public override IdentityError PasswordRequiresNonAlphanumeric()
            => Make(nameof(PasswordRequiresNonAlphanumeric), Global.Identity_PasswordRequiresNonAlphanumeric);

        public override IdentityError PasswordMismatch()
            => Make(nameof(PasswordMismatch), Global.Identity_PasswordMismatch);

        public override IdentityError DuplicateUserName(string userName)
            => Make(nameof(DuplicateUserName), Global.UsernameAlreadyTaken);

        public override IdentityError DuplicateEmail(string email)
            => Make(nameof(DuplicateEmail), Global.EmailAlreadyRegistered);

        public override IdentityError InvalidEmail(string? email)
            => Make(nameof(InvalidEmail), Global.InvalidEmail);

        public override IdentityError InvalidToken()
            => Make(nameof(InvalidToken), Global.InvalidResetToken);

        public override IdentityError UserAlreadyInRole(string role)
            => Make(nameof(UserAlreadyInRole), Global.Failed);

        public override IdentityError DefaultError()
            => Make(nameof(DefaultError), Global.Failed);
    }
}

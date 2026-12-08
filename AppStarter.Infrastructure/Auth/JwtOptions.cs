namespace AppStarter.Infrastructure.Auth
{
    /// <summary>
    /// "Jwt" section of appsettings.json (AppStarter.Api).
    /// SecretKey is a SECRET: never in appsettings.json. On your machine:
    ///   dotnet user-secrets set "Jwt:SecretKey" "a-long-random-text-of-at-least-32-characters"
    /// On the server: the environment variable Jwt__SecretKey.
    /// </summary>
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>The access token is short: if it leaks, it stops working soon.</summary>
        public int AccessTokenMinutes { get; set; } = 15;

        /// <summary>The refresh token is long: the app uses it to get a new access token without asking for the password.</summary>
        public int RefreshTokenDays { get; set; } = 30;

        /// <summary>Stops the application at start-up, with a clear message, when the settings are missing or weak.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
                throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience are missing in appsettings.json.");

            if (string.IsNullOrWhiteSpace(SecretKey) || SecretKey.Length < 32)
                throw new InvalidOperationException(
                    "Jwt:SecretKey is missing or shorter than 32 characters. Set it as a secret: " +
                    "dotnet user-secrets set \"Jwt:SecretKey\" \"<random text, 32+ characters>\" (environment variable Jwt__SecretKey on the server). " +
                    "See README.md.");
        }
    }
}

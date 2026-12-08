using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AppStarter.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AppStarter.Infrastructure.Auth
{
    /// <summary>Makes the two kinds of tokens of the API.</summary>
    public class JwtTokenFactory
    {
        /// <summary>The name of the claim that carries the user's security stamp (see the JWT events in the API).</summary>
        public const string SecurityStampClaim = "security_stamp";

        private readonly JwtOptions _options;

        public JwtTokenFactory(IOptions<JwtOptions> options) => _options = options.Value;

        /// <summary>
        /// The ACCESS token: a signed JWT (JSON Web Token) the app sends with every call
        /// (Authorization: Bearer ...). It says who the user is and what roles they have, and it expires quickly.
        /// </summary>
        public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(ApplicationUser user, IEnumerable<string> roles, string securityStamp)
        {
            var expires = DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.UserName ?? string.Empty),
                new(SecurityStampClaim, securityStamp),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            };
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                Expires = expires,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
                    SecurityAlgorithms.HmacSha256),
            };

            return (new JsonWebTokenHandler().CreateToken(descriptor), expires);
        }

        /// <summary>
        /// The REFRESH token: just a long random text (not a JWT). The app keeps it safely and, when the access
        /// token expires, trades it for a new pair. We store only its hash, so a leaked database can't be used.
        /// </summary>
        public (string Token, string Hash, DateTime ExpiresAtUtc) CreateRefreshToken()
        {
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
                .Replace('+', '-').Replace('/', '_').TrimEnd('=');

            return (token, Hash(token), DateTime.UtcNow.AddDays(_options.RefreshTokenDays));
        }

        /// <summary>SHA-256 of the token, as text. The same token always gives the same hash, so we can look it up.</summary>
        public static string Hash(string token)
            => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}

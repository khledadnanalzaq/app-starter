using AppStarter.Application.Services.Account;
using AppStarter.Application.Services.Auth;
using AppStarter.Infrastructure.Services.Account;
using AppStarter.Infrastructure.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppStarter.Infrastructure.Auth
{
    public static class AuthExtensions
    {
        /// <summary>The services only the API needs (tokens, sign in, account). Called once from AppStarter.Api/Program.cs.</summary>
        public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
            services.AddSingleton<JwtTokenFactory>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();

            // The reset token (step 3 of "forgot password") is valid for a short time.
            services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(15));
            return services;
        }
    }
}

using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace AppStarter.Web.RateLimiting
{
    public static class RateLimitPolicies
    {
        // Sign in / forgot password / reset password: stops password guessing and email spam.
        public const string Auth = "auth";
    }

    public static class RateLimitSetup
    {
        /// <summary>
        /// Built into .NET: at most 10 requests per minute from the same IP address on the actions
        /// marked [EnableRateLimiting(RateLimitPolicies.Auth)]. Request 11 gets "429 Too Many Requests".
        /// </summary>
        public static IServiceCollection AddAppRateLimiting(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0,
                        }));
            });

            return services;
        }
    }
}

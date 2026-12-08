using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using AppStarter.Application.Resources;
using AppStarter.Infrastructure.Auth;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace AppStarter.Api.Common
{
    public static class RateLimitPolicies
    {
        // Sign in / register / forgot password: stops password guessing and SMS/email spam.
        public const string Auth = "auth";
    }

    /// <summary>The settings of the API, one method per topic, so Program.cs stays short and readable.</summary>
    public static class ApiSetup
    {
        // ---------------- Languages: the app sends  Accept-Language: ar  (or en) ----------------
        public static IServiceCollection AddApiLocalization(this IServiceCollection services)
        {
            services.Configure<RequestLocalizationOptions>(options =>
            {
                var cultures = new[] { "en", "ar" }.Select(c => new CultureInfo(c)).ToList();

                options.DefaultRequestCulture = new RequestCulture("en");
                options.SupportedCultures = cultures;
                options.SupportedUICultures = cultures;
                options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
            });

            return services;
        }

        // ---------------- CORS: which websites (browsers) may call the API ----------------
        // Mobile apps are not browsers and don't need CORS; a website on another address does.
        public static IServiceCollection AddApiCors(this IServiceCollection services, IConfiguration configuration)
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            services.AddCors(options => options.AddDefaultPolicy(policy =>
            {
                if (origins.Length > 0)
                    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
            }));

            return services;
        }

        // ---------------- Rate limiting: at most 10 calls per minute per IP on sensitive endpoints ----------------
        public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
        {
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.HttpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(Global.TooManyRequests), token);
                };

                options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            });

            return services;
        }

        // ---------------- OpenAPI (the machine-readable description) + the lock icon on protected endpoints ----------------
        public static IServiceCollection AddApiOpenApi(this IServiceCollection services)
        {
            services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Info = new OpenApiInfo
                    {
                        Title = "AppStarter API",
                        Version = "v1",
                        Description = "REST API: sign in, refresh token, forgot password, account and banners."
                    };

                    document.Components ??= new OpenApiComponents();
                    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        Description = "Paste the accessToken you got from /api/auth/login (without the word Bearer)."
                    };
                    return Task.CompletedTask;
                });

                // Only endpoints that need a signed-in user get the lock.
                options.AddOperationTransformer((operation, context, cancellationToken) =>
                {
                    var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                    var needsLogin = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();

                    if (needsLogin)
                    {
                        operation.Security ??= [];
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                        });
                    }
                    return Task.CompletedTask;
                });
            });

            return services;
        }

        // ---------------- Sign in with a JWT token ----------------
        public static IServiceCollection AddApiJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            jwt.Validate(); // stops the start-up with a clear message when the settings are missing

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    // Keep the claim names exactly as we wrote them in the token (no renaming behind our back).
                    options.MapInboundClaims = false;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero, // an expired token is expired, no grace period
                        NameClaimType = ClaimTypes.Name,
                        RoleClaimType = ClaimTypes.Role,
                    };

                    options.Events = new JwtBearerEvents
                    {
                        // After the signature is OK: is the user still allowed in? (deactivated, deleted, password changed...)
                        OnTokenValidated = async context =>
                        {
                            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                            var user = await userManager.GetUserAsync(context.Principal!);

                            if (user == null || !user.IsActive || user.IsDeleted)
                            {
                                context.Fail("The account is not active.");
                                return;
                            }

                            // The token carries the user's "security stamp" at the time it was made. Changing the password
                            // or "sign out everywhere" changes the stamp, so every older token stops working at once.
                            var stampInToken = context.Principal!.FindFirstValue(JwtTokenFactory.SecurityStampClaim);
                            if (stampInToken != await userManager.GetSecurityStampAsync(user))
                                context.Fail("The session is no longer valid.");
                        },

                        // 401: no token / bad token. Answer in the normal shape instead of an empty page.
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            await context.Response.WriteAsJsonAsync(ApiResponse.Fail(Global.Unauthorized));
                        },

                        // 403: signed in, but not allowed to do this.
                        OnForbidden = async context =>
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            await context.Response.WriteAsJsonAsync(ApiResponse.Fail(Global.Forbidden));
                        }
                    };
                });

            return services;
        }
    }
}

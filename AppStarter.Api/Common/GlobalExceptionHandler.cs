using AppStarter.Application.Resources;
using Microsoft.AspNetCore.Diagnostics;

namespace AppStarter.Api.Common
{
    /// <summary>
    /// Catches any exception nobody handled and answers 500 in the normal ApiResponse shape.
    /// The user gets a general message; the real error goes to the log only (an exception message can reveal
    /// table names, paths or secrets). Registered in Program.cs with AddExceptionHandler.
    /// </summary>
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(Global.Failed), cancellationToken);
            return true;
        }
    }
}

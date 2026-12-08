using System.Security.Claims;
using AppStarter.Api.Common;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AppStarter.Api.Controllers
{
    /// <summary>
    /// What every controller of the API shares: the answer helpers (OperationResult -> HTTP status + ApiResponse)
    /// and "who is calling". Controllers stay thin: they call a service and turn its result into an answer.
    /// </summary>
    [ApiController]
    [Produces("application/json")]
    public abstract class BaseApiController : ControllerBase
    {
        /// <summary>The signed-in user's id, from the token. Never take the id from the request body or URL for "my" data.</summary>
        protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        /// <summary>IP address and device of the caller (saved with the refresh token).</summary>
        protected ClientInfo GetClientInfo()
        {
            var device = Request.Headers.UserAgent.ToString();
            if (device.Length > 256) device = device[..256];

            return new ClientInfo(HttpContext.Connection.RemoteIpAddress?.ToString(), string.IsNullOrWhiteSpace(device) ? null : device);
        }

        /// <summary>OperationResult with data -> 200 (or the status you pass, e.g. 201) + { success, data }.</summary>
        protected IActionResult ToResponse<T>(OperationResult<T> result, int successStatus = StatusCodes.Status200OK)
            => result.Success
                ? StatusCode(successStatus, ApiResponse.Ok(result.Data!, result.Message))
                : Error(result.Status, result.Message);

        /// <summary>OperationResult without data -> 200 + { success, message }.</summary>
        protected IActionResult ToResponse(OperationResult result, int successStatus = StatusCodes.Status200OK)
            => result.Success
                ? StatusCode(successStatus, ApiResponse.Ok(result.Message))
                : Error(result.Status, result.Message);

        /// <summary>The HTTP status that matches what happened.</summary>
        protected IActionResult Error(OperationStatus status, string message)
        {
            var code = status switch
            {
                OperationStatus.NotFound => StatusCodes.Status404NotFound,
                OperationStatus.Unauthorized => StatusCodes.Status401Unauthorized,
                OperationStatus.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest,
            };

            return StatusCode(code, ApiResponse.Fail(message));
        }
    }
}

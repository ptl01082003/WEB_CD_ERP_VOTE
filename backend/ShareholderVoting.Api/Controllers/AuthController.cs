using Microsoft.AspNetCore.Mvc;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Services;

namespace ShareholderVoting.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    /// <summary>
    /// Authenticates an admin/BTC user and returns a JWT Bearer token for protected APIs.
    /// </summary>
    [HttpPost("login")]
    [HttpPost("/api/admin/login")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AdminLoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorEnvelope), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AdminLoginResponse>> Login([FromBody] AdminLoginRequest request, CancellationToken cancellationToken)
    {
        return Ok(await authService.LoginAsync(request, HttpContext.BuildRequestMetadata(), cancellationToken));
    }
}

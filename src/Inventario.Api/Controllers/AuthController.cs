using Inventario.Api.Common.Extensions;
using Inventario.Api.Contracts.Auth;
using Inventario.Api.Security;
using Inventario.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Inventario.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, IRefreshTokenService refreshTokenService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await authService.LoginAsync(request, ClientIp, cancellationToken);

        if (resultado is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Credenciales inválidas",
                detail: "El nombre de usuario o la contraseña no son correctos.");
        }

        return Ok(resultado);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("token")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await authService.RefreshAsync(request, ClientIp, cancellationToken);

        if (resultado is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Refresh token inválido",
                detail: "El refresh token expiró, fue revocado o no es válido.");
        }

        return Ok(resultado);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting("token")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request, ClientIp, cancellationToken);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var usuarioId = User.GetUsuarioId();
        await refreshTokenService.RevocarTodosAsync(
            usuarioId,
            ClientIp,
            "LOGOUT_TODAS_LAS_SESIONES",
            cancellationToken);

        return NoContent();
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
}

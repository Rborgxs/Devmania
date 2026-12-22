using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DevMania.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("email-code")]
    [EndpointSummary("Envia um código de 6 dígitos para o e-mail (vale 15 minutos).")]
    [EnableRateLimiting(RateLimitPolicies.EmailCode)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SendEmailCode(SendEmailCodeRequest request, CancellationToken cancellationToken)
    {
        await auth.SendEmailCodeAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("email-code/verify")]
    [EndpointSummary("Confere o código sem consumi-lo (etapa de verificação do cadastro).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmailCode(VerifyEmailCodeRequest request, CancellationToken cancellationToken)
    {
        await auth.VerifyEmailCodeAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("register")]
    [EndpointSummary("Cria a conta com o código verificado e devolve o JWT.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await auth.RegisterAsync(request, cancellationToken);
        return Created("/api/v1/players/me", response);
    }

    [HttpGet("username-available")]
    [EndpointSummary("Diz se o nome de usuário está livre (o cadastro consulta enquanto o jogador digita).")]
    [ProducesResponseType<UserNameAvailabilityResponse>(StatusCodes.Status200OK)]
    public Task<UserNameAvailabilityResponse> UserNameAvailable([FromQuery] string? userName, CancellationToken cancellationToken) =>
        auth.CheckUserNameAsync(userName, cancellationToken);

    [HttpPost("login")]
    [EndpointSummary("Entra com e-mail ou nome de usuário e senha.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken cancellationToken) =>
        auth.LoginAsync(request, cancellationToken);

    [HttpPost("password")]
    [Authorize]
    [EndpointSummary("Troca a senha (mesma política do cadastro). Devolve um token novo; as outras sessões caem.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<AuthResponse> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var response = await auth.ChangePasswordAsync(userId, request, cancellationToken);
        SessionStamp.Forget(HttpContext.RequestServices, userId);
        return response;
    }

    [HttpPost("logout-all")]
    [Authorize]
    [EndpointSummary("Sai de todos os dispositivos: nenhum token emitido antes vale mais (inclusive o atual).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await auth.LogoutAllAsync(userId, cancellationToken);
        SessionStamp.Forget(HttpContext.RequestServices, userId);
        return NoContent();
    }
}

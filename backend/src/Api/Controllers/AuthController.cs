using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DevMania.Api.Controllers;

/// <summary>Cadastro com código de e-mail, registro e login.</summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Envia um código de 6 dígitos para o e-mail (vale 15 minutos).</summary>
    [HttpPost("email-code")]
    [EnableRateLimiting(RateLimitPolicies.EmailCode)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SendEmailCode(SendEmailCodeRequest request, CancellationToken cancellationToken)
    {
        await auth.SendEmailCodeAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Confere o código sem consumi-lo (etapa de verificação do cadastro).</summary>
    [HttpPost("email-code/verify")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmailCode(VerifyEmailCodeRequest request, CancellationToken cancellationToken)
    {
        await auth.VerifyEmailCodeAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Cria a conta com o código verificado e devolve o JWT. A conta nova recebe 50 de ouro.</summary>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await auth.RegisterAsync(request, cancellationToken);
        return Created("/api/v1/players/me", response);
    }

    /// <summary>Diz se o nome de usuário está livre (o cadastro consulta enquanto o jogador digita).</summary>
    [HttpGet("username-available")]
    [ProducesResponseType<UserNameAvailabilityResponse>(StatusCodes.Status200OK)]
    public Task<UserNameAvailabilityResponse> UserNameAvailable([FromQuery] string? userName, CancellationToken cancellationToken) =>
        auth.CheckUserNameAsync(userName, cancellationToken);

    /// <summary>Entra com e-mail ou nome de usuário e senha. Devolve o JWT (válido por 8 horas).</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken cancellationToken) =>
        auth.LoginAsync(request, cancellationToken);
}

using DevMania.Domain.Enums;
using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/players")]
[Produces("application/json")]
public sealed class PlayersController(PlayerService players, PlayerOverviewService overview, AccountService account,
    PlayerLookupService lookup) : ControllerBase
{
    [HttpGet("me/settings")]
    [EndpointSummary("Preferências de aviso no inbox (conselhos, convites, eventos, pet).")]
    [ProducesResponseType<PlayerSettingsDto>(StatusCodes.Status200OK)]
    public Task<PlayerSettingsDto> GetSettings(CancellationToken cancellationToken) =>
        account.GetSettingsAsync(User.GetUserId(), cancellationToken);

    [HttpPut("me/settings")]
    [EndpointSummary("Liga ou desliga os avisos do inbox; os campos omitidos ficam como estão.")]
    [ProducesResponseType<PlayerSettingsDto>(StatusCodes.Status200OK)]
    public Task<PlayerSettingsDto> UpdateSettings(UpdatePlayerSettingsRequest request, CancellationToken cancellationToken) =>
        account.UpdateSettingsAsync(User.GetUserId(), request, cancellationToken);

    [HttpDelete("me")]
    [EndpointSummary("Exclui a conta (confirmação pelo nome de usuário): anonimiza os dados e encerra as sessões.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteMe([FromBody] DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await account.DeleteAsync(userId, request, cancellationToken);
        SessionStamp.Forget(HttpContext.RequestServices, userId);
        return NoContent();
    }

    [HttpGet("me/profile")]
    [EndpointSummary("Pop-up do perfil: ratings, vitórias e derrotas, quests resolvidas, ofensiva, mestre, pet e guilda.")]
    [ProducesResponseType<PlayerProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerProfileDto> GetProfile(CancellationToken cancellationToken) =>
        overview.GetProfileAsync(User.GetUserId(), cancellationToken);

    [HttpGet("lookup")]
    [EndpointSummary("Busca um jogador pelo nome de usuário: perfil público e a relação (amigo, convite enviado ou recebido).")]
    [ProducesResponseType<PlayerLookupDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PlayerLookupDto> Lookup([FromQuery] string? userName, CancellationToken cancellationToken) =>
        lookup.LookupAsync(User.GetUserId(), userName, cancellationToken);

    [HttpGet("{userId:guid}/profile")]
    [EndpointSummary("Perfil de um amigo: o mesmo do pop-up do perfil, mais presença, amizade e o placar dos amistosos.")]
    [ProducesResponseType<FriendProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<FriendProfileDto> GetFriendProfile(Guid userId, CancellationToken cancellationToken) =>
        overview.GetFriendProfileAsync(User.GetUserId(), userId, cancellationToken);

    [HttpGet("me/streak")]
    [EndpointSummary("Calendário da ofensiva no mês (padrão: o mês atual): dias da sequência, recompensas e a próxima.")]
    [ProducesResponseType<StreakCalendarDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<StreakCalendarDto> GetStreak([FromQuery] int? year, [FromQuery] int? month, CancellationToken cancellationToken) =>
        overview.GetStreakCalendarAsync(User.GetUserId(), year, month, cancellationToken);

    [HttpGet("me/ledger")]
    [EndpointSummary("Histórico do livro-razão, mais recente primeiro, com filtro por moeda e o motivo em texto.")]
    [ProducesResponseType<LedgerPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<LedgerPageDto> GetLedger([FromQuery] Currency? currency, CancellationToken cancellationToken, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10) =>
        overview.GetLedgerAsync(User.GetUserId(), currency, page, pageSize, cancellationToken);

    [HttpGet("me")]
    [EndpointSummary("Perfil, saldos, liga e ratings.")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> GetMe(CancellationToken cancellationToken) =>
        players.GetMeAsync(User.GetUserId(), cancellationToken);

    [HttpPut("me")]
    [EndpointSummary("Edita nome de exibição, bio, linguagem preferida e mestre.")]
    [ProducesResponseType<PlayerMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public Task<PlayerMeResponse> UpdateMe(UpdatePlayerRequest request, CancellationToken cancellationToken) =>
        players.UpdateMeAsync(User.GetUserId(), request, cancellationToken);
}

[ApiController]
[Route("api/v1/masters")]
[Produces("application/json")]
public sealed class MastersController(PlayerService players) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Mestres disponíveis no cadastro.")]
    [ProducesResponseType<IReadOnlyList<MasterDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<MasterDto>> List(CancellationToken cancellationToken) =>
        players.ListMastersAsync(cancellationToken);
}

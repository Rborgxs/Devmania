using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

/// <summary>
/// Hub do duelo (seção 9.3), em <c>/hubs/duel</c>. O cliente chama <see cref="JoinMatch"/> ao abrir a
/// tela (e de novo depois de reconectar) e recebe os eventos de <see cref="DuelEvents"/>. O servidor
/// é a autoridade: o cliente só pede ações, e o resultado chega pelos eventos.
/// </summary>
[Authorize]
public sealed class DuelHub(DuelCoordinator coordinator, DuelConnectionTracker connections, ILogger<DuelHub> logger) : Hub
{
    public static string GroupOf(Guid matchId) => $"match:{matchId}";

    private Guid UserId => Context.User!.GetUserId();

    public override Task OnConnectedAsync()
    {
        connections.Connected(UserId);
        return base.OnConnectedAsync();
    }

    /// <summary>Fechou a última conexão: começam os 30 s para voltar, e o adversário segue jogando.</summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = UserId;
        if (connections.Disconnected(userId))
        {
            try
            {
                await coordinator.PlayerDisconnectedAsync(userId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro ao registrar a queda do jogador {UserId}", userId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Entra (ou volta) na partida e recebe o estado completo: problema, prazo, placar, fila e rascunho.</summary>
    public async Task<MatchStateDto> JoinMatch(Guid matchId)
    {
        var state = await coordinator.JoinAsync(UserId, matchId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(matchId));
        return state;
    }

    /// <summary>"Testar": o código entra na fila única de validação da partida.</summary>
    public Task Submit(Guid matchId, string code) =>
        coordinator.SubmitAsync(UserId, matchId, code ?? string.Empty, Context.ConnectionAborted);

    public Task SaveDraft(Guid matchId, string code)
    {
        if ((code ?? string.Empty).Length > Domain.Entities.Submission.MaxCodeLength)
        {
            throw AppException.Validation("code_too_long", "O código passou do tamanho máximo de 50 mil caracteres.");
        }

        return coordinator.SaveDraftAsync(UserId, matchId, code ?? string.Empty);
    }

    public Task RequestSkip(Guid matchId) => coordinator.RequestSkipAsync(UserId, matchId, Context.ConnectionAborted);

    public Task AnswerSkip(Guid matchId, bool accept) => coordinator.AnswerSkipAsync(UserId, matchId, accept, Context.ConnectionAborted);

    public Task Forfeit(Guid matchId) => coordinator.ForfeitAsync(UserId, matchId, Context.ConnectionAborted);

    public Task SendChat(Guid matchId, string text) => coordinator.SendChatAsync(UserId, matchId, text ?? string.Empty, Context.ConnectionAborted);

    public Task Report(Guid matchId, ReportReason reason, string? comment)
    {
        if (!Enum.IsDefined(reason))
        {
            throw AppException.Validation("invalid_reason", "Escolha o motivo da denúncia.");
        }

        return coordinator.ReportAsync(UserId, matchId, reason, comment, Context.ConnectionAborted);
    }
}

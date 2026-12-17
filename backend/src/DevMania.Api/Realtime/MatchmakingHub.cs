using DevMania.Api.Security;
using DevMania.Application.Features.Duels;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DevMania.Api.Realtime;

/// <summary>
/// Hub da fila (seção 9.3), em <c>/hubs/matchmaking</c>. Eventos para o cliente: <c>QueueStatus</c>
/// (a cada 5 s, com o tempo de espera e a faixa atual) e <c>MatchFound</c> (com o id da partida).
/// Fechar a conexão tira o jogador da fila.
/// </summary>
[Authorize]
public sealed class MatchmakingHub(MatchmakingService matchmaking) : Hub
{
    private Guid UserId => Context.User!.GetUserId();

    public Task EnterQueue(GameMode mode) => matchmaking.EnterAsync(UserId, mode, Context.ConnectionAborted);

    public void LeaveQueue() => matchmaking.Leave(UserId);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        matchmaking.Leave(UserId);
        return base.OnDisconnectedAsync(exception);
    }
}

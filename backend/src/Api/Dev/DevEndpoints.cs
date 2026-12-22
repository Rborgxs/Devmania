using System.Security.Claims;
using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Players;
using DevMania.Application.Features.Shop;
using DevMania.Application.Features.Tournaments;

namespace DevMania.Api.Dev;

public static class DevEndpoints
{
    public static bool IsEnabled(IHostEnvironment environment) =>
        environment.IsDevelopment() || environment.IsEnvironment("Testing");

    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/dev")
            .RequireAuthorization()
            .WithTags("Dev (só no Development)");

        group.MapPost("/leagues/close-week", async (WeeklyCloseService close, GameCalendar calendar, CancellationToken cancellationToken) =>
                TypedResults.Ok(await close.ForceCloseCurrentWeekAsync(calendar.UtcNow, cancellationToken)))
            .WithSummary("Virada de semana agora")
            .WithDescription("Termina a semana atual neste instante e roda o mesmo fechamento do job de domingo: promoção, " +
                "rebaixamento, fora do ranking e a semana nova com bits zerados.")
            .Produces<WeeklyCloseReportDto>();

        group.MapPost("/wallet/grant", async (DevGrantRequest request, ClaimsPrincipal user, DevWalletService wallet,
                CancellationToken cancellationToken) =>
            {
                var currency = request.Currency
                    ?? throw AppException.Validation("invalid_currency", "Escolha a moeda: Gold ou Jewel.");
                return TypedResults.Ok(await wallet.GrantAsync(user.GetUserId(), currency, request.Amount, cancellationToken));
            })
            .WithSummary("Crédito de ouro ou joias")
            .WithDescription("Lança um crédito (motivo DevGrant) no livro-razão do jogador logado, para testar a loja.")
            .Produces<WalletDto>();

        group.MapPost("/players/league", async (DevLeagueRequest request, ClaimsPrincipal user, DevLeagueService leagues,
                CancellationToken cancellationToken) =>
            {
                var league = request.League
                    ?? throw AppException.Validation("invalid_league", "Escolha a liga: Madeira, Pedra, Safira, Rubi, Ametista, Diamante ou Cristal.");
                return TypedResults.Ok(await leagues.SetAsync(user.GetUserId(), league, request.Division ?? 1, cancellationToken));
            })
            .WithSummary("Definir a liga do jogador")
            .WithDescription("Coloca o jogador logado direto numa divisão (e marca a colocação como feita), para testar o Fix " +
                "(desde Safira) e o Style (desde Rubi) sem subir de liga.")
            .Produces<DevLeagueDto>();

        group.MapPost("/players/seed", async (DevSeedRequest? request, ClaimsPrincipal user, DevSeedService seed,
                CancellationToken cancellationToken) =>
            {
                Guid? caller = user.Identity?.IsAuthenticated == true ? user.GetUserId() : null;
                return TypedResults.Ok(await seed.SeedAsync(request ?? new DevSeedRequest(), caller, cancellationToken));
            })
            .AllowAnonymous()
            .WithSummary("Contas de teste em lote")
            .WithDescription("Cria de 1 a 20 contas (teste1, teste2… com senha teste1234 por padrão), já com liga, ouro e joias, " +
                "amigas entre si e de quem chamou a rota (se estiver logado). Não precisa de código de e-mail. " +
                "ratingMin/ratingMax espalham o rating dos modos entre as contas; rankedWeek registra partidas ranqueadas na semana " +
                "(5 ou mais coloca no grupo da liga).")
            .Produces<DevSeedResultDto>();

        group.MapPost("/tournaments/advance", async (TournamentScheduler scheduler, CancellationToken cancellationToken) =>
                TypedResults.Ok(await scheduler.AdvanceClockAsync(cancellationToken)))
            .WithSummary("Adiantar o relógio do torneio")
            .WithDescription("Traz o próximo marco do torneio para agora (fechar inscrições, abrir a janela das 20h, o W.O. das 21h " +
                "ou o fim às 23h) e roda o mesmo passo do TournamentJob. Chame várias vezes para ir da inscrição ao pagamento.")
            .Produces<TournamentTickReportDto>();

        return app;
    }
}

public sealed record DevLeagueRequest(DevMania.Domain.Enums.League? League, int? Division);

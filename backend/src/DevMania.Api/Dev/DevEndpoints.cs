using System.Security.Claims;
using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Leagues;
using DevMania.Application.Features.Shop;

namespace DevMania.Api.Dev;

/// <summary>
/// Atalhos para testar localmente o que depende do calendário ou de dinheiro. Só existem no
/// Development (e no ambiente Testing dos testes de integração); em Staging e Production as rotas
/// nem são mapeadas.
/// </summary>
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

        return app;
    }
}

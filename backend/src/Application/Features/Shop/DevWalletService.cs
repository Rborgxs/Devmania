using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Shop;

/// <summary>
/// Crédito de ouro ou joias para testar a loja. A Api só expõe no Development: a compra de joias
/// com dinheiro chega na fase 6. Passa pelo livro-razão como qualquer movimento (motivo DevGrant).
/// </summary>
public sealed class DevWalletService(IPlayerRepository players, ILedgerRepository ledger, IUnitOfWork unitOfWork, GameCalendar calendar)
{
    public Task<WalletDto> GrantAsync(Guid userId, Currency currency, int amount, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(currency))
        {
            throw AppException.Validation("invalid_currency", "Moeda desconhecida.");
        }

        if (amount <= 0)
        {
            throw AppException.Validation("invalid_amount", "O valor precisa ser positivo.");
        }

        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var profile = await players.GetProfileAsync(userId, ct)
                ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

            ledger.Add(profile.Post(currency, amount, LedgerReason.DevGrant, null, null, calendar.UtcNow));
            await unitOfWork.SaveChangesAsync(ct);
            return new WalletDto(profile.GoldBalance, profile.JewelBalance);
        }, cancellationToken);
    }
}

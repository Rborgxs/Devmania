using System.Text.Json.Serialization;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Pets;

public sealed record PetDto(int ItemId, string Name, string? Nickname, ItemRarity Rarity, string? AssetUrl, int Hunger, int Happiness, bool Sad, bool Equipped,
    DateTime? CanPlayAt);

public sealed record PetCareResultDto(PetDto Pet, WalletDto Wallet);

[JsonConverter(typeof(JsonStringEnumConverter<PetCareAction>))]
public enum PetCareAction
{
    Feed = 1,
    Play = 2
}

public sealed record PetRenameRequest
{
    public string? Name { get; init; }
}

public sealed record PetCareRequest
{
    public PetCareAction? Action { get; init; }
}

public sealed class PetService(IShopRepository shop, IPlayerRepository players, ILedgerRepository ledger, IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public async Task<IReadOnlyList<PetDto>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var owned = await OwnedPetItemsAsync(userId, cancellationToken);
        var states = (await shop.GetPetsAsync(userId, cancellationToken)).ToDictionary(p => p.ItemId);

        // Pet comprado antes do cuidado existir: chega com fome e felicidade cheias.
        var adopted = false;
        foreach (var item in owned.Where(i => !states.ContainsKey(i.Id)))
        {
            var state = PetState.Adopt(userId, item.Id, now);
            shop.Add(state);
            states[item.Id] = state;
            adopted = true;
        }

        if (adopted)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var equipped = await EquippedPetAsync(userId, cancellationToken);
        return owned.Select(i => ToDto(i, states[i.Id], equipped == i.Id, now)).ToList();
    }

    public async Task<PetCareResultDto> CareAsync(Guid userId, int itemId, PetCareAction action, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(action))
        {
            throw AppException.Validation("invalid_action", "Escolha Feed (alimentar) ou Play (brincar).");
        }

        var item = (await OwnedPetItemsAsync(userId, cancellationToken)).SingleOrDefault(i => i.Id == itemId)
            ?? throw AppException.NotFound("pet_not_owned", "Você não tem este pet.");

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = calendar.UtcNow;
            var profile = await players.GetProfileAsync(userId, ct)
                ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");

            var state = await shop.GetPetAsync(userId, itemId, ct);
            if (state is null)
            {
                state = PetState.Adopt(userId, itemId, now);
                shop.Add(state);
            }

            if (action == PetCareAction.Feed)
            {
                ledger.Add(profile.Post(Currency.Gold, -PetCareRules.FeedCostGold, LedgerReason.PetFood, "Pet", itemId.ToString(), now));
                state.Feed(now);
            }
            else
            {
                state.Play(now);
            }

            await unitOfWork.SaveChangesAsync(ct);
            var equipped = await EquippedPetAsync(userId, ct);
            return new PetCareResultDto(ToDto(item, state, equipped == itemId, now), new WalletDto(profile.GoldBalance, profile.JewelBalance));
        }, cancellationToken);
    }

    public async Task<PetDto> RenameAsync(Guid userId, int itemId, string? name, CancellationToken cancellationToken)
    {
        var item = (await OwnedPetItemsAsync(userId, cancellationToken)).SingleOrDefault(i => i.Id == itemId)
            ?? throw AppException.NotFound("pet_not_owned", "Você não tem este pet.");

        var now = calendar.UtcNow;
        var state = await shop.GetPetAsync(userId, itemId, cancellationToken);
        if (state is null)
        {
            state = PetState.Adopt(userId, itemId, now);
            shop.Add(state);
        }

        state.Rename(name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var equipped = await EquippedPetAsync(userId, cancellationToken);
        return ToDto(item, state, equipped == itemId, now);
    }

    private async Task<IReadOnlyList<Item>> OwnedPetItemsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var inventory = await shop.GetInventoryAsync(userId, cancellationToken);
        var items = await shop.GetItemsAsync(inventory.Select(i => i.ItemId), cancellationToken);
        return items.Where(i => i.Type == ItemType.Pet).OrderBy(i => i.Id).ToList();
    }

    private async Task<int?> EquippedPetAsync(Guid userId, CancellationToken cancellationToken) =>
        (await shop.GetEquippedAsync(userId, cancellationToken)).FirstOrDefault(e => e.Slot == ItemSlot.Pet)?.ItemId;

    private static PetDto ToDto(Item item, PetState state, bool equipped, DateTime now) => new(item.Id, item.Name, state.Nickname, item.Rarity, item.AssetUrl,
        state.HungerNow(now), state.HappinessNow(now), state.IsSad(now), equipped, state.CanPlayAt(now));
}

using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Features.Social;

// Avisa no inbox quem tem pet triste, uma vez por dia por pet.
public sealed class PetCareReminderService(ISocialRepository social, IShopRepository shop, IUnitOfWork unitOfWork, GameCalendar calendar)
{
    public async Task<int> SendAsync(CancellationToken cancellationToken)
    {
        var now = calendar.UtcNow;
        var today = calendar.Today;
        var due = (await social.GetAllPetsAsync(cancellationToken)).Where(p => p.NeedsCareNotice(now, today, calendar.GameDate)).ToList();
        if (due.Count == 0)
        {
            return 0;
        }

        var names = (await shop.GetItemsAsync(due.Select(p => p.ItemId).Distinct(), cancellationToken)).ToDictionary(i => i.Id, i => i.Name);
        foreach (var pet in due)
        {
            var name = names.GetValueOrDefault(pet.ItemId, "Seu pet");
            await social.AddNoticeAsync(InboxMessage.Create(pet.UserId, InboxKind.PetCare, $"{name} precisa de você",
                $"{name} está com fome ({pet.HungerNow(now)}) ou triste ({pet.HappinessNow(now)}). Passe no Veterinário.", now).WithItem(pet.ItemId), cancellationToken);
            pet.CareNoticeSent(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return due.Count;
    }
}

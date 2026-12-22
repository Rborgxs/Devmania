using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;

namespace DevMania.Application.Features.Social;

public sealed class InboxService(ISocialRepository social, IShopRepository shop, IUnitOfWork unitOfWork, GameCalendar calendar)
{
    public const int Kept = 50;

    public async Task<InboxDto> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var messages = await social.GetInboxAsync(userId, Kept, cancellationToken);
        var unread = await social.CountUnreadAsync(userId, cancellationToken);
        var itemIds = messages.Where(m => m.ItemId is not null).Select(m => m.ItemId!.Value).Distinct().ToList();
        var assets = itemIds.Count == 0
            ? new Dictionary<int, string?>()
            : (await shop.GetItemsAsync(itemIds, cancellationToken)).ToDictionary(i => i.Id, i => i.AssetUrl);
        return new InboxDto(messages.Select(m => InboxMessageDto.From(m, m.ItemId is { } id ? assets.GetValueOrDefault(id) : null)).ToList(), unread);
    }

    public async Task<InboxDto> MarkReadAsync(Guid userId, Guid messageId, CancellationToken cancellationToken)
    {
        var message = await social.GetMessageAsync(userId, messageId, cancellationToken)
            ?? throw AppException.NotFound("message_not_found", "Mensagem não encontrada.");
        message.MarkRead(calendar.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ListAsync(userId, cancellationToken);
    }

    public async Task<InboxDto> MarkAllReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var message in await social.GetUnreadAsync(userId, cancellationToken))
        {
            message.MarkRead(calendar.UtcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ListAsync(userId, cancellationToken);
    }
}

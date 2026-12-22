using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;

namespace DevMania.Application.Features.Social;

public static class NotificationGate
{
    // Cria o aviso só se o jogador não desligou esse tipo nas Configurações. A pendência em si (convite de
    // amizade, de guilda) não depende disso: continua em Amigos e na Guilda.
    public static async Task AddNoticeAsync(this ISocialRepository social, InboxMessage message, CancellationToken cancellationToken)
    {
        var settings = await social.GetSettingsAsync(message.UserId, cancellationToken);
        if (settings is null || settings.Allows(message.Kind))
        {
            social.Add(message);
        }
    }
}

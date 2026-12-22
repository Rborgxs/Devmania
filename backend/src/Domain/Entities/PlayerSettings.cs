using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

// Preferências de aviso no inbox. Sem registro, tudo ligado.
public class PlayerSettings
{
    private PlayerSettings()
    {
    }

    public Guid UserId { get; private set; }
    public bool MentorTips { get; private set; } = true;
    public bool Invites { get; private set; } = true;
    public bool Events { get; private set; } = true;
    public bool PetCare { get; private set; } = true;

    public static PlayerSettings CreateDefault(Guid userId) => new() { UserId = userId };

    public void Update(bool? mentorTips, bool? invites, bool? events, bool? petCare)
    {
        MentorTips = mentorTips ?? MentorTips;
        Invites = invites ?? Invites;
        Events = events ?? Events;
        PetCare = petCare ?? PetCare;
    }

    // Avisos que não têm preferência (boas-vindas, resultado da semana, recompensa da guilda) sempre chegam.
    public bool Allows(InboxKind kind) => kind switch
    {
        InboxKind.MentorReminder => MentorTips,
        InboxKind.FriendInvite or InboxKind.HouseInvite or InboxKind.GuildInvite => Invites,
        InboxKind.TournamentCancelled or InboxKind.TournamentPrize => Events,
        InboxKind.PetCare => PetCare,
        _ => true
    };
}

using System.Text.RegularExpressions;
using DevMania.Domain.Common;

namespace DevMania.Domain.Guilds;

public enum GuildRole
{
    Leader = 1,
    Officer = 2,
    Member = 3
}

public enum GuildRewardKind
{
    Challenge = 1,
    Event = 2
}

public partial class Guild
{
    public const int NameMin = 3;
    public const int NameMax = 30;
    public const int DescriptionMax = 200;

    private Guild()
    {
    }

    public static Guild Create(string name, string tag, string? description, Guid ownerId, DateTime nowUtc,
        string? emblemIcon = null, string? emblemColor = null)
    {
        emblemIcon = string.IsNullOrWhiteSpace(emblemIcon) ? GuildRules.DefaultEmblemIcon : emblemIcon.Trim();
        emblemColor = string.IsNullOrWhiteSpace(emblemColor) ? GuildRules.DefaultEmblemColor : emblemColor.Trim();
        if (!GuildRules.EmblemIcons.Contains(emblemIcon) || !GuildRules.EmblemColors.Contains(emblemColor))
        {
            throw new DomainException("Escolha um ícone e uma cor da lista para o emblema.", "invalid_guild_emblem");
        }

        name = (name ?? string.Empty).Trim();
        tag = (tag ?? string.Empty).Trim().ToUpperInvariant();
        description = description?.Trim();

        if (name.Length is < NameMin or > NameMax)
        {
            throw new DomainException($"O nome da guilda tem de {NameMin} a {NameMax} caracteres.", "invalid_guild_name");
        }

        if (!TagPattern().IsMatch(tag))
        {
            throw new DomainException("A tag tem de 2 a 4 letras ou números.", "invalid_guild_tag");
        }

        if (description is { Length: > DescriptionMax })
        {
            throw new DomainException($"A descrição tem até {DescriptionMax} caracteres.", "invalid_guild_description");
        }

        return new Guild
        {
            Id = Guid.NewGuid(),
            Name = name,
            Tag = tag,
            Description = string.IsNullOrEmpty(description) ? null : description,
            OwnerId = ownerId,
            CreatedAt = nowUtc,
            EmblemIcon = emblemIcon,
            EmblemColor = emblemColor
        };
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Tag { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid OwnerId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string EmblemIcon { get; private set; } = GuildRules.DefaultEmblemIcon;
    public string EmblemColor { get; private set; } = GuildRules.DefaultEmblemColor;

    public void TransferTo(Guid userId) => OwnerId = userId;

    [GeneratedRegex("^[A-Z0-9]{2,4}$")]
    private static partial Regex TagPattern();
}

public class GuildMember
{
    private GuildMember()
    {
    }

    public GuildMember(Guid guildId, Guid userId, GuildRole role, DateTime joinedAt)
    {
        GuildId = guildId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }

    public Guid GuildId { get; private set; }
    public Guid UserId { get; private set; }
    public GuildRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }

    public void ChangeRole(GuildRole role) => Role = role;
}

public class GuildInvite
{
    private GuildInvite()
    {
    }

    public GuildInvite(Guid guildId, Guid userId, Guid invitedById, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        GuildId = guildId;
        UserId = userId;
        InvitedById = invitedById;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid GuildId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid InvitedById { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? AnsweredAt { get; private set; }
    public bool? Accepted { get; private set; }

    public bool IsOpen => AnsweredAt is null;

    public void Answer(bool accepted, DateTime nowUtc)
    {
        if (!IsOpen)
        {
            throw new DomainException("Este convite já foi respondido.", "invite_answered");
        }

        Accepted = accepted;
        AnsweredAt = nowUtc;
    }
}

// Cada quest ou treino resolvido por um membro: conta para o desafio do clã e tira vida do chefe da semana.
public class GuildActivity
{
    public const int SourceKeyMax = 80;

    private GuildActivity()
    {
    }

    public GuildActivity(Guid guildId, Guid userId, string sourceKey, int damage, DateTime createdAt)
    {
        GuildId = guildId;
        UserId = userId;
        SourceKey = sourceKey.Length > SourceKeyMax ? sourceKey[..SourceKeyMax] : sourceKey;
        Damage = damage;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public Guid GuildId { get; private set; }
    public Guid UserId { get; private set; }
    public string SourceKey { get; private set; } = string.Empty;
    public int Damage { get; private set; }
    public DateTime CreatedAt { get; private set; }
}

// Recompensa paga uma vez por membro e período (a chave composta impede pagar de novo).
public class GuildReward
{
    private GuildReward()
    {
    }

    public GuildReward(Guid userId, GuildRewardKind kind, string periodKey, Guid guildId, int gold, DateTime paidAt)
    {
        UserId = userId;
        Kind = kind;
        PeriodKey = periodKey;
        GuildId = guildId;
        Gold = gold;
        PaidAt = paidAt;
    }

    public Guid UserId { get; private set; }
    public GuildRewardKind Kind { get; private set; }
    public string PeriodKey { get; private set; } = string.Empty;
    public Guid GuildId { get; private set; }
    public int Gold { get; private set; }
    public DateTime PaidAt { get; private set; }
}

// O chefe da semana: inimigo controlado pelo jogo, igual para todas as guildas.
public class WorldEvent
{
    private WorldEvent()
    {
    }

    public WorldEvent(string name, string enemy, string description, int hpPerMember, DateTime startsAt, DateTime endsAt)
    {
        Name = name;
        Enemy = enemy;
        Description = description;
        HpPerMember = hpPerMember;
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Enemy { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int HpPerMember { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    public bool IsActive(DateTime nowUtc) => nowUtc >= StartsAt && nowUtc < EndsAt;

    public void Close(DateTime nowUtc) => ClosedAt ??= nowUtc;
}

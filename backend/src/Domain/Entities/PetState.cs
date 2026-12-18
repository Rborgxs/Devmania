using DevMania.Domain.Common;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Estado de um pet do jogador (tabela PetStates, seção 13.4 e Apêndice A.9). Guarda fome e
/// felicidade como estavam no último cuidado; o valor atual é calculado na leitura, caindo
/// <see cref="PetCareRules.DecayPerHour"/> por hora, sem job.
/// </summary>
public class PetState
{
    private PetState()
    {
    }

    public Guid UserId { get; private set; }
    public int ItemId { get; private set; }

    /// <summary>Fome no momento de <see cref="HungerAt"/> (100 = alimentado).</summary>
    public int Hunger { get; private set; }

    /// <summary>Felicidade no momento de <see cref="HappinessAt"/>.</summary>
    public int Happiness { get; private set; }

    public DateTime HungerAt { get; private set; }
    public DateTime HappinessAt { get; private set; }

    /// <summary>Última alimentação ou brincadeira.</summary>
    public DateTime LastCaredAt { get; private set; }

    /// <summary>Última brincadeira (uma por hora).</summary>
    public DateTime? LastPlayedAt { get; private set; }

    public DateTime? LastCareNoticeAt { get; private set; }

    // Um aviso de pet triste por dia, no máximo.
    public bool NeedsCareNotice(DateTime nowUtc, DateOnly today, Func<DateTime, DateOnly> toGameDate) =>
        IsSad(nowUtc) && (LastCareNoticeAt is not { } last || toGameDate(last) < today);

    public void CareNoticeSent(DateTime nowUtc) => LastCareNoticeAt = nowUtc;

    /// <summary>Pet recém-comprado: fome e felicidade cheias.</summary>
    public static PetState Adopt(Guid userId, int itemId, DateTime nowUtc) => new()
    {
        UserId = userId,
        ItemId = itemId,
        Hunger = PetCareRules.Max,
        Happiness = PetCareRules.Max,
        HungerAt = nowUtc,
        HappinessAt = nowUtc,
        LastCaredAt = nowUtc
    };

    public int HungerNow(DateTime nowUtc) => PetCareRules.Decayed(Hunger, HungerAt, nowUtc);
    public int HappinessNow(DateTime nowUtc) => PetCareRules.Decayed(Happiness, HappinessAt, nowUtc);
    public bool IsSad(DateTime nowUtc) => PetCareRules.IsSad(HungerNow(nowUtc), HappinessNow(nowUtc));

    /// <summary>Quando dá para brincar de novo (nulo = já dá).</summary>
    public DateTime? CanPlayAt(DateTime nowUtc) =>
        LastPlayedAt is { } last && nowUtc < last + PetCareRules.PlayCooldown ? last + PetCareRules.PlayCooldown : null;

    /// <summary>Alimentar: +40 de fome. O ouro é cobrado pelo serviço, no livro-razão.</summary>
    public void Feed(DateTime nowUtc)
    {
        Hunger = Math.Min(PetCareRules.Max, HungerNow(nowUtc) + PetCareRules.FeedAmount);
        HungerAt = PetCareRules.Advance(HungerAt, nowUtc);
        LastCaredAt = nowUtc;
    }

    /// <summary>Brincar: +30 de felicidade, grátis, uma vez por hora.</summary>
    public void Play(DateTime nowUtc)
    {
        if (CanPlayAt(nowUtc) is { } next)
        {
            var minutes = (int)Math.Ceiling((next - nowUtc).TotalMinutes);
            throw new DomainException($"Seu pet ainda está cansado. Dá para brincar de novo em {minutes} min.", "pet_tired");
        }

        Happiness = Math.Min(PetCareRules.Max, HappinessNow(nowUtc) + PetCareRules.PlayAmount);
        HappinessAt = PetCareRules.Advance(HappinessAt, nowUtc);
        LastPlayedAt = nowUtc;
        LastCaredAt = nowUtc;
    }
}

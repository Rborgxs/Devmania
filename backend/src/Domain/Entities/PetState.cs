using DevMania.Domain.Common;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

public class PetState
{
    private PetState()
    {
    }

    public Guid UserId { get; private set; }
    public int ItemId { get; private set; }

    public const int NicknameMaxLength = 20;

    public string? Nickname { get; private set; }

    public int Hunger { get; private set; }

    public int Happiness { get; private set; }

    public DateTime HungerAt { get; private set; }
    public DateTime HappinessAt { get; private set; }

    public DateTime LastCaredAt { get; private set; }

    public DateTime? LastPlayedAt { get; private set; }

    public DateTime? LastCareNoticeAt { get; private set; }

    // Um aviso de pet triste por dia, no máximo.
    public bool NeedsCareNotice(DateTime nowUtc, DateOnly today, Func<DateTime, DateOnly> toGameDate) =>
        IsSad(nowUtc) && (LastCareNoticeAt is not { } last || toGameDate(last) < today);

    public void CareNoticeSent(DateTime nowUtc) => LastCareNoticeAt = nowUtc;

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

    public void Rename(string? nickname)
    {
        var name = nickname?.Trim() ?? "";
        if (name.Length is 0 or > NicknameMaxLength)
        {
            throw new DomainException($"O nome do pet precisa ter de 1 a {NicknameMaxLength} caracteres.", "invalid_pet_name");
        }

        Nickname = name;
    }

    public int HungerNow(DateTime nowUtc) => PetCareRules.Decayed(Hunger, HungerAt, nowUtc);
    public int HappinessNow(DateTime nowUtc) => PetCareRules.Decayed(Happiness, HappinessAt, nowUtc);
    public bool IsSad(DateTime nowUtc) => PetCareRules.IsSad(HungerNow(nowUtc), HappinessNow(nowUtc));

    public DateTime? CanPlayAt(DateTime nowUtc) =>
        LastPlayedAt is { } last && nowUtc < last + PetCareRules.PlayCooldown ? last + PetCareRules.PlayCooldown : null;

    public void Feed(DateTime nowUtc)
    {
        Hunger = Math.Min(PetCareRules.Max, HungerNow(nowUtc) + PetCareRules.FeedAmount);
        HungerAt = PetCareRules.Advance(HungerAt, nowUtc);
        LastCaredAt = nowUtc;
    }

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

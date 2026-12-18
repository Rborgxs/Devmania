using DevMania.Domain.Common;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Entities;

/// <summary>
/// Perfil do jogador (tabela PlayerProfiles). Guarda o saldo de ouro e joias, que só muda por
/// <see cref="Post"/>: cada movimento gera um <see cref="LedgerEntry"/> e incrementa
/// <see cref="Version"/>, o token de concorrência que impede gasto duplo.
/// </summary>
public class PlayerProfile
{
    public const int DisplayNameMaxLength = 40;
    public const int BioMaxLength = 280;

    private PlayerProfile()
    {
    }

    public Guid UserId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public string? Bio { get; private set; }
    public int? MasterId { get; private set; }
    public ProgrammingLanguage PreferredLanguage { get; private set; }
    public int GoldBalance { get; private set; }
    public int JewelBalance { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Master? Master { get; private set; }

    public static PlayerProfile Create(Guid userId, string displayName, int? masterId, DateTime nowUtc)
    {
        var profile = new PlayerProfile
        {
            UserId = userId,
            MasterId = masterId,
            PreferredLanguage = ProgrammingLanguage.JavaScript,
            CreatedAt = nowUtc
        };
        profile.Rename(displayName);
        return profile;
    }

    public void Rename(string displayName)
    {
        var trimmed = displayName?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > DisplayNameMaxLength)
        {
            throw new DomainException($"O nome de exibição deve ter de 1 a {DisplayNameMaxLength} caracteres.", "invalid_display_name");
        }

        DisplayName = trimmed;
    }

    public void UpdateBio(string? bio)
    {
        var trimmed = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        if (trimmed?.Length > BioMaxLength)
        {
            throw new DomainException($"A bio pode ter no máximo {BioMaxLength} caracteres.", "invalid_bio");
        }

        Bio = trimmed;
    }

    public void ChangePreferredLanguage(ProgrammingLanguage language)
    {
        if (!Enum.IsDefined(language))
        {
            throw new DomainException("Linguagem não suportada.", "invalid_language");
        }

        PreferredLanguage = language;
    }

    public void ChooseMaster(int masterId) => MasterId = masterId;

    public int Balance(Currency currency) => currency switch
    {
        Currency.Gold => GoldBalance,
        Currency.Jewel => JewelBalance,
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, "Moeda desconhecida.")
    };

    /// <summary>
    /// Lança um movimento no livro-razão: positivo credita, negativo debita.
    /// Um débito maior que o saldo é recusado.
    /// </summary>
    public LedgerEntry Post(Currency currency, int amount, LedgerReason reason, string? refType, string? refId, DateTime nowUtc)
    {
        if (amount == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Um lançamento não pode ter valor zero.");
        }

        var newBalance = Balance(currency) + amount;
        if (newBalance < 0)
        {
            var name = currency == Currency.Gold ? "ouro" : "joias";
            throw new InsufficientFundsException($"Saldo de {name} insuficiente: você tem {Balance(currency)} e precisa de {-amount}.");
        }

        if (currency == Currency.Gold)
        {
            GoldBalance = newBalance;
        }
        else
        {
            JewelBalance = newBalance;
        }

        Version++;
        return new LedgerEntry(UserId, currency, amount, reason, refType, refId, newBalance, nowUtc);
    }

    /// <summary>Bônus de boas-vindas (Apêndice A.1.3).</summary>
    public LedgerEntry GrantSignupBonus(DateTime nowUtc) =>
        Post(Currency.Gold, PracticeRewards.StartingGold, LedgerReason.SignupBonus, null, null, nowUtc);
}

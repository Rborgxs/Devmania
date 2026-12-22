using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Guilds;

public sealed record BossTemplate(string Name, string Enemy, string Description);

public static class GuildRules
{
    public const int MaxMembers = 20;
    public const int CreationCost = 100;
    public const int ChallengePerMember = 5;
    public const int ChallengeReward = 30;
    public const int EventReward = 50;
    public const int HpPerMember = 300;
    public const int EmblemMaxLength = 16;
    public const string DefaultEmblemIcon = "shield";
    public const string DefaultEmblemColor = "azul";

    // O emblema é um ícone da interface sobre uma cor da paleta; o front tem as mesmas listas.
    public static readonly IReadOnlyList<string> EmblemIcons =
        ["shield", "swords", "flame", "trophy", "key", "code", "terminal", "gem", "heart", "flag", "chest", "map"];

    public static readonly IReadOnlyList<string> EmblemColors =
        ["azul", "vermelho", "verde", "ouro", "roxo", "ciano", "laranja", "cinza"];

    // Os chefes giram a cada semana, na ordem.
    public static readonly IReadOnlyList<BossTemplate> Bosses =
    [
        new("O Cultista do Laço Infinito", "cultista-1", "Ele prende o reino num laço que nunca termina. Cada problema resolvido afrouxa o feitiço."),
        new("O Fantasma do Null", "fantasma", "Aparece onde ninguém checou o valor. Só código correto o espanta."),
        new("A Sacerdotisa da Recursão", "cultista-3", "Invoca cópias de si mesma sem caso base. Derrube-a antes que o reino estoure a pilha."),
        new("O Líder do Culto do Off-by-One", "lider", "Sempre erra por um. A guilda precisa acertar por todos."),
        new("O Cultista das Variáveis Globais", "cultista-5", "Muda tudo de todos os lugares. Resolva problemas para isolar o estrago.")
    ];

    public static BossTemplate BossFor(DateOnly weekStart) =>
        Bosses[(int)((weekStart.DayNumber / 7L) % Bosses.Count)];

    // A liga média da guilda: a média das ligas de quem tem uma, arredondada.
    public static League? AverageLeague(IEnumerable<League?> leagues)
    {
        var values = leagues.Where(l => l.HasValue).Select(l => (int)l!.Value).ToList();
        return values.Count == 0 ? null : (League)(int)Math.Round(values.Average(), MidpointRounding.AwayFromZero);
    }

    public static int ChallengeGoal(int members) => ChallengePerMember * Math.Max(1, members);

    public static int BossHp(int hpPerMember, int members) => hpPerMember * Math.Max(1, members);

    public static int QuestDamage(QuestKind kind, Difficulty? difficulty, int? weeklyLevel) => kind == QuestKind.Weekly
        ? 10 * (weeklyLevel ?? 1)
        : DifficultyDamage(difficulty ?? Difficulty.Easy);

    public static int DifficultyDamage(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => 10,
        Difficulty.Medium => 20,
        Difficulty.Hard => 40,
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Dificuldade desconhecida.")
    };

    public static void EnsureCanInvite(GuildRole role)
    {
        if (role == GuildRole.Member)
        {
            throw new DomainException("Só o líder e os oficiais convidam.", "guild_forbidden");
        }
    }

    public static void EnsureCanKick(GuildRole actor, GuildRole target)
    {
        var allowed = actor == GuildRole.Leader ? target != GuildRole.Leader : actor == GuildRole.Officer && target == GuildRole.Member;
        if (!allowed)
        {
            throw new DomainException("Você não pode expulsar este membro.", "guild_forbidden");
        }
    }

    public static void EnsureLeader(GuildRole role)
    {
        if (role != GuildRole.Leader)
        {
            throw new DomainException("Só o líder pode fazer isso.", "guild_forbidden");
        }
    }

    public static void EnsureRoom(int members)
    {
        if (members >= MaxMembers)
        {
            throw new DomainException($"A guilda já tem {MaxMembers} membros.", "guild_full");
        }
    }
}

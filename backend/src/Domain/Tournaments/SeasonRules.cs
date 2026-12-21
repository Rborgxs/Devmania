using DevMania.Domain.Enums;

namespace DevMania.Domain.Tournaments;

public sealed record Season(string Key, string Theme, string Description, GameMode Mode);

// Evento destaque: uma temporada por mês, com tema e modo. O modo é o dos torneios semanais daquele mês.
public static class SeasonRules
{
    private static readonly GameMode[] ModeRotation = [GameMode.Fit, GameMode.Fix, GameMode.Fit, GameMode.Style];

    private static readonly (string Theme, string Description)[] Themes =
    [
        ("Despertar do Gelo", "O reino acorda coberto de neve. Quem aquece o teclado primeiro?"),
        ("Coração de Lava", "O vulcão do leste ruge: só os códigos mais rápidos atravessam a ponte de brasa."),
        ("Bosque das Fadas", "Lanternas mágicas acendem a floresta. Desafios leves, mãos rápidas."),
        ("Maré Arcana", "A maré trouxe pergaminhos antigos. Decifre-os antes do adversário."),
        ("Torre do Relógio", "Cada segundo conta na torre que nunca para de girar."),
        ("Festival da Colheita", "As vilas celebram a colheita com duelos na praça."),
        ("Noite das Estrelas", "O céu limpo do inverno guia os magos até a arena."),
        ("Tempestade de Areia", "O deserto avança e só os mais precisos encontram o caminho."),
        ("Jardim Suspenso", "Raízes e cipós formam a arena flutuante deste mês."),
        ("Baile das Sombras", "Máscaras e ilusões: nada é o que parece no código alheio."),
        ("Forja dos Anões", "Martelos ecoam nas montanhas. Código bem forjado não quebra."),
        ("Luzes do Solstício", "O ano termina em festa e o reino escolhe seus campeões.")
    ];

    public static Season For(DateOnly date)
    {
        var index = date.Year * 12 + date.Month - 1;
        var (theme, description) = Themes[date.Month - 1];
        return new Season($"{date.Year:D4}-{date.Month:D2}", theme, description, ModeRotation[index % ModeRotation.Length]);
    }
}

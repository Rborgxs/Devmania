using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Infrastructure.Data.Seed;

public static class MasterSeed
{
    public static readonly Master[] All =
    [
        new(1, "Cauã", "Ninja", "Um jovem hábil e veloz em eliminar bugs e frio em suas execuções.",
            "assets/characters/caua_default.png", Traits("Calmo", "Direto", "Detalhista")),
        new(2, "Gaab", "Mago", "Possui um vasto conhecimento em codificação e costuma frequentar lugares públicos para falar sobre imersões.",
            "assets/characters/gaab_default.png", Traits("Prestativo", "Apoiador", "Simpático")),
        new(3, "Kelly", "Valquíria", "Não se engane. O que ela tem de tamanho, ela tem de poder. Não a irrite!",
            "assets/characters/kelly_default.png", Traits("Otimista", "Divertida", "Ombro-amigo")),
        new(4, "Luiz", "Monge", "Mente fria, coração quente... Esse cara sabe como encarar erros de código sem dar um chute no PC.",
            "assets/characters/luiz_default.png", Traits("Calmo", "Investigativo", "Criativo")),
        new(5, "Marcelle", "Arqueira", "Tão dócil! Tem uma ótima precisão nos códigos e um bom papo caso queira conversar do seu projeto.",
            "assets/characters/marcelle_default.png", Traits("Ombro-amigo", "Otimista", "Empolgada")),
        new(6, "Marcelo", "Elfo Mágico", "Um grande mestre que já guiou vários grandes aventureiros em suas jornadas. Pode ser a sua vez!",
            "assets/characters/marcelo_default.png", Traits("Sério", "Prestativo", "Investigativo")),
        new(7, "Ronald", "Cavaleiro Real", "\"A seu serviço!\", com certeza será um companheiro leal em sua jornada.",
            "assets/characters/ronald_default.png", Traits("Divertido", "Simpático", "Otimista"))
    ];

    private static MasterTrait[] Traits(params string[] labels) => labels.Select(l => new MasterTrait(string.Empty, l)).ToArray();
}

public static class GameModeSeed
{
    public static readonly GameModeSetting[] All =
    [
        new(GameMode.Fit, GameModeRules.BitsMultiplier(GameMode.Fit), 10),
        new(GameMode.Fix, GameModeRules.BitsMultiplier(GameMode.Fix), 10),
        new(GameMode.Style, GameModeRules.BitsMultiplier(GameMode.Style), null)
    ];
}

// O texto da seed não pode depender da quebra de linha do checkout (autocrlf): sempre \n, senão o modelo muda de máquina para máquina.
internal static class SeedText
{
    public static string Raw(this System.Text.Json.JsonElement element) => element.GetRawText().ReplaceLineEndings("\n");
}

public static class TerminalCommandSeed
{
    public static readonly TerminalCommand[] All =
    [
        new(1, "ajuda",
            """
            Comandos disponíveis:
              ajuda               mostra esta lista
              git status          estado do repositório
              git add <arquivo>   prepara as alterações (ou "git add .")
              git diff            mostra o que mudou
              git commit -m "..." registra as alterações
              git log             histórico de commits
              git push            envia para o repositório remoto
              git pull            busca alterações do remoto
              git branch          lista as branches
              ls                  lista os arquivos da quest
              cat <arquivo>       mostra um arquivo da quest (o original)
              pwd                 mostra a pasta atual
              limpar              limpa o terminal
            """.ReplaceLineEndings("\n")),
        new(2, "git status", "On branch main\nYour branch is up to date with 'origin/main'.\n\nnothing to commit, working tree clean"),
        new(3, "git add .", string.Empty),
        new(4, "git commit -m", "[main a1b2c3d] commit registrado\n 1 file changed", matchPrefix: true),
        new(5, "git log", "commit a1b2c3d (HEAD -> main, origin/main)\nAuthor: aventureiro <aventureiro@devmania.dev>\n\n    feat: primeira solução"),
        new(6, "git push", "Enumerating objects: 3, done.\nWriting objects: 100% (3/3), done.\nTo origin\n   9f8e7d6..a1b2c3d  main -> main"),
        new(7, "git pull", "Already up to date."),
        new(8, "git branch", "* main"),
        new(9, "ls", "README.md  solucao"),
        new(10, "pwd", "/home/aventureiro/quest"),
        new(11, "git add", string.Empty, matchPrefix: true),
        new(12, "git diff", "diff --git a/solucao b/solucao\n--- a/solucao\n+++ b/solucao\n@@ alterações da sua solução @@")
    ];
}

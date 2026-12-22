namespace DevMania.Domain.Mentor;

public sealed record SolutionFacts(
    int Lines,
    double AverageLines,
    int SimilarCount,
    int TotalSolutions,
    int LargestGroup,
    int Attempts,
    long DurationMs,
    long? FastThresholdMs,
    bool NestedLoop,
    bool UsesFunctional);

// O comentário do Mestre sobre a solução do jogador: regras fixas, sem IA. Até 3 observações, na ordem de importância.
public static class SolutionMentorRules
{
    public const double ShortFactor = 0.75;
    public const double LongFactor = 1.5;
    public const int ManyAttempts = 4;

    public static string Comment(SolutionFacts facts, string? masterName)
    {
        var notes = new List<string>();

        if (facts.NestedLoop)
        {
            notes.Add("Vejo um laço dentro de outro: funciona, mas cresce rápido. Um mapa (objeto, Map ou dict) costuma evitar a segunda volta.");
        }

        if (facts.TotalSolutions > 1 && facts.AverageLines > 0)
        {
            if (facts.Lines <= facts.AverageLines * ShortFactor)
            {
                notes.Add($"Sua solução tem {facts.Lines} linhas, mais enxuta que a média ({Math.Round(facts.AverageLines)}). Belo corte de espada.");
            }
            else if (facts.Lines >= facts.AverageLines * LongFactor)
            {
                notes.Add($"Sua solução tem {facts.Lines} linhas; a média é {Math.Round(facts.AverageLines)}. Veja as mais curtidas para achar atalhos.");
            }
        }

        if (facts.UsesFunctional)
        {
            notes.Add("Gostei do uso de map, filter e reduce: deixam a intenção clara.");
        }

        if (facts.SimilarCount > 1 && facts.SimilarCount >= facts.LargestGroup)
        {
            notes.Add($"Você seguiu o caminho mais comum: {facts.SimilarCount} aventureiros fizeram igual.");
        }
        else if (facts.SimilarCount <= 1 && facts.TotalSolutions >= 3)
        {
            notes.Add("Ninguém resolveu do seu jeito. Solução original!");
        }

        if (facts.Attempts >= ManyAttempts)
        {
            notes.Add($"Foram {facts.Attempts} envios até passar. Antes de enviar, use o Testar com os casos-limite.");
        }
        else if (facts.Attempts == 1)
        {
            notes.Add("Passou de primeira. Isso é preparo.");
        }

        if (facts.FastThresholdMs is { } fast && facts.DurationMs > 0 && facts.DurationMs <= fast)
        {
            notes.Add("E foi rápido!");
        }

        if (notes.Count == 0)
        {
            notes.Add("Solução correta e direta. Compare com as outras para aprender novos golpes.");
        }

        var signature = string.IsNullOrWhiteSpace(masterName) ? string.Empty : $" — {masterName}";
        return string.Join(' ', notes.Take(3)) + signature;
    }
}

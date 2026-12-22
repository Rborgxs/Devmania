using DevMania.Domain.Mentor;

namespace DevMania.Domain.Tests.Rules;

public class SolutionMentorRulesTests
{
    private static SolutionFacts Facts(int lines = 8, double average = 8, int similar = 2, int total = 10, int largest = 5, int attempts = 2,
        long duration = 600_000, long? fast = 300_000, bool nested = false, bool functional = false) =>
        new(lines, average, similar, total, largest, attempts, duration, fast, nested, functional);

    [Fact]
    public void NestedLoop_ComesFirst()
    {
        var text = SolutionMentorRules.Comment(Facts(nested: true, functional: true, attempts: 1), "Aldric");
        Assert.StartsWith("Vejo um laço dentro de outro", text);
        Assert.EndsWith("— Aldric", text);
    }

    [Fact]
    public void ShortAndFunctional_ArePraised()
    {
        var text = SolutionMentorRules.Comment(Facts(lines: 3, average: 8, functional: true), null);
        Assert.Contains("mais enxuta que a média (8)", text);
        Assert.Contains("map, filter e reduce", text);
    }

    [Fact]
    public void LongSolution_PointsToTheMostLiked() =>
        Assert.Contains("Veja as mais curtidas", SolutionMentorRules.Comment(Facts(lines: 20, average: 8), null));

    [Fact]
    public void MostCommonPath_AndOriginalPath()
    {
        Assert.Contains("caminho mais comum: 5 aventureiros", SolutionMentorRules.Comment(Facts(similar: 5, largest: 5), null));
        Assert.Contains("Solução original", SolutionMentorRules.Comment(Facts(similar: 1, total: 6), null));
    }

    [Fact]
    public void Attempts_AndSpeed()
    {
        Assert.Contains("Foram 5 envios", SolutionMentorRules.Comment(Facts(attempts: 5, similar: 1, total: 1), null));
        var fast = SolutionMentorRules.Comment(Facts(attempts: 1, similar: 1, total: 1, duration: 120_000), null);
        Assert.Contains("Passou de primeira", fast);
        Assert.Contains("foi rápido", fast);
    }

    [Fact]
    public void AtMostThreeNotes_AndAFallback()
    {
        var many = SolutionMentorRules.Comment(Facts(lines: 2, average: 10, nested: true, functional: true, attempts: 6, similar: 5, largest: 5), null);
        // Laço aninhado, solução curta e funcional entram; a 4ª observação (tentativas) fica de fora.
        Assert.Contains("laço dentro de outro", many);
        Assert.Contains("mais enxuta", many);
        Assert.Contains("map, filter e reduce", many);
        Assert.DoesNotContain("Foram 6 envios", many);

        var plain = SolutionMentorRules.Comment(Facts(similar: 1, total: 1, attempts: 2, fast: null), null);
        Assert.Contains("Solução correta e direta", plain);
    }
}

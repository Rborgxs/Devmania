using DevMania.Domain.Enums;

namespace DevMania.Domain.Mentor;

public enum AdviceKind
{
    Start = 1,
    Train = 2,
    Review = 3,
    Complexity = 4,
    RunFirst = 5,
    LevelUp = 6
}

public enum MentorQuestion
{
    WhyFailed = 1,
    ImproveTime = 2,
    WhatNext = 3
}

// Um envio (Verificar) da Prática ou da Academia, com o assunto do problema.
public sealed record AttemptSample(Topic Topic, bool Passed, ErrorType Error, long DurationMs, DateTime At);

public sealed record TopicAggregate(Topic Topic, int Attempts, int Successes, long AvgDurationMs, DateTime? LastPracticedAt,
    int SyntaxErrors, int RuntimeErrors, int TimeoutErrors, int WrongAnswers);

public sealed record MentorAdvice(AdviceKind Kind, Topic? Topic);

public sealed record MentorAnswer(string Text, string? Link);

public sealed record LastAttempt(Topic? Topic, int PassedTests, int TotalTests, ErrorType Error, long DurationMs);

public static class TopicNames
{
    public static string Label(Topic topic) => topic switch
    {
        Topic.Arrays => "arrays",
        Topic.Strings => "textos",
        Topic.Objects => "objetos e mapas",
        Topic.StacksQueues => "pilhas e filas",
        Topic.Recursion => "recursão",
        Topic.Math => "matemática",
        _ => throw new ArgumentOutOfRangeException(nameof(topic), topic, "Assunto desconhecido.")
    };

    public static string AcademyLink(Topic? topic) => topic is null ? "/academia" : $"/academia?assunto={topic}";
}

public static class MentorRules
{
    public const int RecentDays = 30;
    public const double LowAccuracy = 0.6;
    public const int MinAttemptsForAccuracy = 5;
    public const int StaleDays = 3;
    public const double HighAccuracy = 0.8;
    public const int MaxAdvicePerDay = 3;
    public const int InactivityDays = 3;

    // Estatísticas por assunto: taxa de acerto, tempo e erros dos últimos 30 dias; a última prática olha tudo que veio.
    public static IReadOnlyList<TopicAggregate> Aggregate(IEnumerable<AttemptSample> samples, DateTime nowUtc)
    {
        var since = nowUtc.AddDays(-RecentDays);
        return samples
            .GroupBy(s => s.Topic)
            .Select(g =>
            {
                var recent = g.Where(s => s.At >= since).ToList();
                return new TopicAggregate(
                    g.Key,
                    recent.Count,
                    recent.Count(s => s.Passed),
                    recent.Count == 0 ? 0 : (long)recent.Average(s => s.DurationMs),
                    g.Max(s => s.At),
                    recent.Count(s => !s.Passed && s.Error == ErrorType.Syntax),
                    recent.Count(s => !s.Passed && s.Error == ErrorType.Runtime),
                    recent.Count(s => !s.Passed && s.Error == ErrorType.Timeout),
                    recent.Count(s => !s.Passed && s.Error == ErrorType.WrongAnswer));
            })
            .OrderBy(a => a.Topic)
            .ToList();
    }

    // Até 3 conselhos, nesta ordem: assuntos fracos, assuntos parados, o erro mais comum, subir a dificuldade.
    public static IReadOnlyList<MentorAdvice> Advise(IReadOnlyList<PlayerTopicStat> stats, DateTime nowUtc)
    {
        if (stats.Count == 0 || stats.All(s => s.Attempts == 0 && s.LastPracticedAt is null))
        {
            return [new MentorAdvice(AdviceKind.Start, null)];
        }

        var advice = new List<MentorAdvice>();

        advice.AddRange(stats
            .Where(s => s.Attempts >= MinAttemptsForAccuracy && s.SuccessRate < LowAccuracy)
            .OrderBy(s => s.SuccessRate)
            .Select(s => new MentorAdvice(AdviceKind.Train, s.Topic)));

        advice.AddRange(stats
            .Where(s => s.LastPracticedAt is { } last && nowUtc - last >= TimeSpan.FromDays(StaleDays))
            .Where(s => advice.All(a => a.Topic != s.Topic))
            .OrderBy(s => s.LastPracticedAt)
            .Select(s => new MentorAdvice(AdviceKind.Review, s.Topic)));

        var errors = new[]
        {
            (Kind: AdviceKind.Complexity, Count: stats.Sum(s => s.TimeoutErrors), Topic: stats.MaxBy(s => s.TimeoutErrors)!.Topic),
            (Kind: AdviceKind.RunFirst, Count: stats.Sum(s => s.SyntaxErrors), Topic: stats.MaxBy(s => s.SyntaxErrors)!.Topic)
        };
        var wrong = stats.Sum(s => s.WrongAnswers + s.RuntimeErrors);
        var topError = errors.MaxBy(e => e.Count);
        if (topError.Count > 0 && topError.Count >= wrong)
        {
            advice.Add(new MentorAdvice(topError.Kind, topError.Topic));
        }

        var practiced = stats.Where(s => s.Attempts > 0).ToList();
        if (practiced.Count > 0 && practiced.All(s => s.SuccessRate > HighAccuracy))
        {
            advice.Add(new MentorAdvice(AdviceKind.LevelUp, null));
        }

        return advice.Take(MaxAdvicePerDay).ToList();
    }

    public static bool ShouldRemind(DateTime? lastActivityAt, DateTime? lastReminderAt, DateTime nowUtc)
    {
        if (lastActivityAt is null || nowUtc - lastActivityAt.Value < TimeSpan.FromDays(InactivityDays))
        {
            return false;
        }

        return lastReminderAt is null || nowUtc - lastReminderAt.Value >= TimeSpan.FromDays(InactivityDays);
    }

    public static string Text(MentorAdvice advice, PlayerTopicStat? stat, DateTime nowUtc)
    {
        var topic = advice.Topic is { } t ? TopicNames.Label(t) : null;
        return advice.Kind switch
        {
            AdviceKind.Start => "Ainda não vi você treinar. Resolva as quests do dia e compre um treino na Academia: assim eu descubro onde posso ajudar.",
            AdviceKind.Train => $"Você acertou {Percent(stat)} dos envios de {topic} no último mês. Um treino de {topic} na Academia vai firmar a base.",
            AdviceKind.Review => $"Faz {DaysSince(stat, nowUtc)} dias que você não pratica {topic}. Uma revisão rápida evita esquecer.",
            AdviceKind.Complexity => $"Muitos dos seus envios estouram o tempo, principalmente em {topic}. Procure laços dentro de laços e pense em guardar resultados num mapa.",
            AdviceKind.RunFirst => $"Vários envios voltaram com erro de sintaxe, principalmente em {topic}. Use o Rodar antes do Verificar: ele mostra o erro sem gastar a tentativa.",
            AdviceKind.LevelUp => "Você está acertando mais de 80% em tudo que pratica. Hora de subir a dificuldade dos treinos.",
            _ => throw new ArgumentOutOfRangeException(nameof(advice), advice.Kind, "Conselho desconhecido.")
        };
    }

    public static string Link(MentorAdvice advice) => advice.Kind switch
    {
        AdviceKind.RunFirst => "/masmorra",
        _ => TopicNames.AcademyLink(advice.Topic)
    };

    public static string ReminderText(PlayerTopicStat? stalest, int daysAway) => stalest is null
        ? $"Faz {daysAway} dias que você não aparece na Masmorra. As quests de hoje já estão esperando."
        : $"Faz {daysAway} dias que você não pratica. Que tal começar por {TopicNames.Label(stalest.Topic)}? As quests de hoje já estão esperando.";

    // Chat sem IA: a resposta sai do último envio e das recomendações do dia.
    public static MentorAnswer Answer(MentorQuestion question, LastAttempt? last, PlayerTopicStat? stat, MentorAdvice? topAdvice,
        PlayerTopicStat? topAdviceStat, DateTime nowUtc)
    {
        switch (question)
        {
            case MentorQuestion.WhyFailed:
                if (last is null)
                {
                    return new MentorAnswer("Ainda não vi um envio seu aqui. Clique em Verificar e eu olho o resultado com você.", null);
                }

                if (last.TotalTests > 0 && last.PassedTests == last.TotalTests)
                {
                    return new MentorAnswer("Seu último envio passou em todos os testes. Nada para corrigir!", null);
                }

                return new MentorAnswer(last.Error switch
                {
                    ErrorType.Syntax => "O código nem chegou a rodar: há um erro de sintaxe. Confira parênteses, chaves e vírgulas perto da linha que o terminal apontou.",
                    ErrorType.Runtime => $"O código quebrou durante a execução ({last.PassedTests} de {last.TotalTests} testes passaram). Veja se você acessa uma posição que não existe ou usa um valor nulo.",
                    ErrorType.Timeout => "O código passou do tempo limite. Provavelmente há um laço que não termina ou um laço dentro de outro em uma entrada grande.",
                    _ => $"{last.PassedTests} de {last.TotalTests} testes passaram: a lógica está quase lá. Teste os casos-limite: lista vazia, um elemento só, números negativos e repetidos."
                }, null);

            case MentorQuestion.ImproveTime:
                if (stat is null || stat.Attempts == 0)
                {
                    return new MentorAnswer("Leia os exemplos antes de codar e escreva primeiro a solução mais simples que funcione. Depois de passar, melhore.", null);
                }

                if (stat.TimeoutErrors > 0)
                {
                    return new MentorAnswer($"Em {TopicNames.Label(stat.Topic)}, {stat.TimeoutErrors} envio(s) estouraram o tempo. Troque buscas repetidas numa lista por um mapa (objeto ou Map): a consulta fica instantânea.",
                        TopicNames.AcademyLink(stat.Topic));
                }

                var minutes = Math.Max(1, (int)Math.Round(stat.AvgDurationMs / 60000.0));
                return new MentorAnswer($"Você leva em média {minutes} min por envio em {TopicNames.Label(stat.Topic)}. Treinos curtos do assunto na Academia deixam os padrões automáticos.",
                    TopicNames.AcademyLink(stat.Topic));

            case MentorQuestion.WhatNext:
                if (topAdvice is null)
                {
                    return new MentorAnswer("Resolva as quests do dia: elas me dão o que eu preciso para indicar o próximo passo.", "/masmorra");
                }

                return new MentorAnswer(Text(topAdvice, topAdviceStat, nowUtc), Link(topAdvice));

            default:
                throw new ArgumentOutOfRangeException(nameof(question), question, "Pergunta desconhecida.");
        }
    }

    private static string Percent(PlayerTopicStat? stat) => stat is null ? "poucos" : $"{Math.Round(stat.SuccessRate * 100)}%";

    private static int DaysSince(PlayerTopicStat? stat, DateTime nowUtc) =>
        stat?.LastPracticedAt is { } last ? Math.Max(MentorRules.StaleDays, (int)(nowUtc - last).TotalDays) : StaleDays;
}

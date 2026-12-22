using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Solutions;

// A solução pública de um jogador para um problema, numa linguagem: a do último envio que passou em tudo.
public class QuestSolution
{
    public const int HashLength = 64;

    private QuestSolution()
    {
    }

    public QuestSolution(Guid userId, int questProblemId, ProgrammingLanguage language, string code, string normalizedHash,
        int attempts, long durationMs, DateTime nowUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        QuestProblemId = questProblemId;
        Language = language;
        Code = code;
        NormalizedHash = normalizedHash;
        Attempts = Math.Max(1, attempts);
        DurationMs = Math.Max(0, durationMs);
        CreatedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int QuestProblemId { get; private set; }
    public ProgrammingLanguage Language { get; private set; }

    // Quest de um arquivo: o código. Desafio em projeto: JSON com os arquivos editáveis.
    public string Code { get; private set; } = string.Empty;
    public string NormalizedHash { get; private set; } = string.Empty;

    // Envios até passar e o tempo na quest, para o comentário do Mestre (da primeira vez que passou).
    public int Attempts { get; private set; }
    public long DurationMs { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void Replace(string code, string normalizedHash, DateTime nowUtc)
    {
        Code = code;
        NormalizedHash = normalizedHash;
        UpdatedAt = nowUtc;
    }
}

public class SolutionLike
{
    private SolutionLike()
    {
    }

    public SolutionLike(Guid solutionId, Guid userId, DateTime createdAt)
    {
        SolutionId = solutionId;
        UserId = userId;
        CreatedAt = createdAt;
    }

    public Guid SolutionId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
}

public class SolutionComment
{
    public const int TextMax = 500;

    private SolutionComment()
    {
    }

    public static SolutionComment Create(Guid solutionId, Guid userId, string? text, DateTime nowUtc)
    {
        text = (text ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            throw new DomainException("Escreva o comentário.", "empty_comment");
        }

        if (text.Length > TextMax)
        {
            throw new DomainException($"O comentário tem até {TextMax} caracteres.", "comment_too_long");
        }

        return new SolutionComment { SolutionId = solutionId, UserId = userId, Text = text, CreatedAt = nowUtc };
    }

    public long Id { get; private set; }
    public Guid SolutionId { get; private set; }
    public Guid UserId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
}

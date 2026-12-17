namespace DevMania.Domain.Enums;

/// <summary>Tipo de tentativa registrada em Submissions: Rodar (testes públicos) ou Verificar (entrega).</summary>
public enum SubmissionKind
{
    Run = 1,
    Submit = 2,

    /// <summary>Envio na fila de validação de um duelo.</summary>
    Duel = 3
}
